using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace CryptoTxt.Utils
{
    internal sealed class LoginConfiguration
    {
        public const int DefaultHashIterations = 310000;
        public const int MinimumHashIterations = 100000;

        public string? Hint { get; init; }
        public string? UserName { get; init; }
        public byte[]? PasswordSalt { get; init; }
        public byte[]? PasswordHash { get; init; }
        public int HashIterations { get; init; } = DefaultHashIterations;
        public string Version { get; init; } = string.Empty;

        public bool ValidateCredentials(string userName, string password)
        {
            if (PasswordSalt == null || PasswordHash == null)
            {
                return false;
            }

            // Deriva o hash mesmo com usuário incorreto para não revelar
            // a existência do nome de usuário pelo tempo de resposta.
            byte[] computedHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                PasswordSalt,
                HashIterations,
                HashAlgorithmName.SHA256,
                PasswordHash.Length);

            try
            {
                bool userMatches = string.Equals(userName, UserName, StringComparison.Ordinal);
                bool passwordMatches = CryptographicOperations.FixedTimeEquals(computedHash, PasswordHash);
                return userMatches & passwordMatches;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(computedHash);
            }
        }
    }

    internal static class LoginConfigurationLoader
    {
        public static LoginConfiguration LoadFromEmbeddedResource()
        {
            return Parse(ReadEmbeddedLoginLines());
        }

        public static string LoadVersionFromEmbeddedResource()
        {
            return Parse(ReadEmbeddedLoginLines()).Version;
        }

        private static List<string> ReadEmbeddedLoginLines()
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            string? resourceName = assembly
                .GetManifestResourceNames()
                .FirstOrDefault(name => name.EndsWith("login.txt", StringComparison.OrdinalIgnoreCase));

            if (resourceName == null)
            {
                throw new InvalidOperationException("login.txt não foi encontrado como recurso embutido.");
            }

            using Stream? resourceStream = assembly.GetManifestResourceStream(resourceName);
            if (resourceStream == null)
            {
                throw new InvalidOperationException("Não foi possível abrir o recurso embutido login.txt.");
            }

            using var reader = new StreamReader(resourceStream, Encoding.UTF8);
            var lines = new List<string>();
            while (!reader.EndOfStream)
            {
                lines.Add(reader.ReadLine() ?? string.Empty);
            }

            return lines;
        }

        private static LoginConfiguration Parse(IEnumerable<string> lines)
        {
            string? hint = null;
            string? userName = null;
            byte[]? passwordSalt = null;
            byte[]? passwordHash = null;
            string? version = null;
            int hashIterations = LoginConfiguration.DefaultHashIterations;

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#", StringComparison.Ordinal) || line.StartsWith(";", StringComparison.Ordinal))
                {
                    continue;
                }

                int separatorIndex = line.IndexOf(':');
                if (separatorIndex <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, separatorIndex).Trim();
                string value = line.Substring(separatorIndex + 1).Trim();

                switch (key.ToLowerInvariant())
                {
                    case "dicadesenha":
                        hint = value;
                        break;
                    case "usuario":
                    case "user":
                        userName = value;
                        break;
                    case "senhahash":
                    case "passwordhash":
                        passwordHash = Convert.FromBase64String(value);
                        break;
                    case "salt":
                        passwordSalt = Convert.FromBase64String(value);
                        break;
                    case "iteracoes":
                    case "iterations":
                        if (!int.TryParse(value, out hashIterations) || hashIterations < LoginConfiguration.MinimumHashIterations)
                        {
                            throw new InvalidOperationException("O valor de iterações do login.txt é inválido.");
                        }
                        break;
                    case "version":
                        string normalizedVersion = value.Trim();
                        if (normalizedVersion.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                        {
                            normalizedVersion = normalizedVersion.Substring(1).Trim();
                        }
                        if (string.IsNullOrWhiteSpace(normalizedVersion))
                        {
                            throw new InvalidOperationException("O campo version do login.txt está vazio.");
                        }
                        version = normalizedVersion;
                        break;
                    case "debug":
                    case "senhapadrao":
                        throw new InvalidOperationException("login.txt contém opção insegura removida. Gere um novo login com hash PBKDF2.");
                    default:
                        throw new InvalidOperationException("login.txt contém credencial legada em texto claro ou campo desconhecido.");
                }
            }

            if (string.IsNullOrWhiteSpace(version))
            {
                throw new InvalidOperationException("O login.txt não contém o campo version.");
            }

            bool hasHashedCredential = !string.IsNullOrWhiteSpace(userName) && passwordSalt != null && passwordHash != null;
            if (!hasHashedCredential)
            {
                throw new InvalidOperationException("login.txt embutido está vazio, mal formatado ou sem hash PBKDF2.");
            }

            if (passwordSalt!.Length < 16)
            {
                throw new InvalidOperationException("O salt do login.txt precisa ter pelo menos 16 bytes.");
            }

            if (passwordHash!.Length < 32)
            {
                throw new InvalidOperationException("O hash do login.txt precisa ter pelo menos 32 bytes.");
            }

            return new LoginConfiguration
            {
                Hint = hint,
                UserName = userName,
                PasswordSalt = passwordSalt,
                PasswordHash = passwordHash,
                HashIterations = hashIterations,
                Version = version
            };
        }
    }
}
