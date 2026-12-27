using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace CryptoTxt
{
    public partial class MainForm : Form
    {
        private const string PlainTextExtension = ".txt";
        private const string EncryptedTextExtension = ".txt.enc";

        public MainForm()
        {
            InitializeComponent();
            Text = $"CryptoTxt - v{AppInfo.Version}";
            UpdateKeyStatusUI();
        }

        private static bool IsPlainTextFile(string path)
        {
            return path.EndsWith(PlainTextExtension, StringComparison.OrdinalIgnoreCase)
                && !path.EndsWith(EncryptedTextExtension, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsEncryptedTextFile(string path)
        {
            return path.EndsWith(EncryptedTextExtension, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsSupportedTxtPath(string path)
        {
            if (Directory.Exists(path))
            {
                return true;
            }

            return File.Exists(path) && (IsPlainTextFile(path) || IsEncryptedTextFile(path));
        }

        private static void ShowTxtOnlyWarning()
        {
            MessageBox.Show(
                "Este aplicativo trabalha somente com arquivos .txt, .txt.enc e pastas contendo esses arquivos.",
                "CryptoTxt",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private void SetSelectedPath(string path)
        {
            if (!IsSupportedTxtPath(path))
            {
                ShowTxtOnlyWarning();
                return;
            }

            txtFilePath.Text = path;
        }

        private void UpdateKeyStatusUI()
        {
            if (Utils.CryptoUtils.IsCustomKeyActive)
            {
                lblKeyStatus.Text = "Chave ativa: Chave Personalizada (CSK3)";
                lblKeyStatus.ForeColor = System.Drawing.Color.FromArgb(40, 167, 69);
                btnImportKey.Text = "Chave Ativa";
                btnImportKey.BackColor = System.Drawing.Color.FromArgb(40, 167, 69);
                btnImportKey.ForeColor = System.Drawing.Color.White;
            }
            else
            {
                lblKeyStatus.Text = "Chave ativa: Chave Padrão (embutida — não é segredo)";
                lblKeyStatus.ForeColor = System.Drawing.Color.DimGray;
                btnImportKey.Text = "Importar Chave";
                btnImportKey.BackColor = System.Drawing.Color.LightGray;
                btnImportKey.ForeColor = System.Drawing.Color.Black;
            }
        }

        internal static string GetAvailablePath(string desiredPath)
        {
            if (!File.Exists(desiredPath))
            {
                return desiredPath;
            }

            string directory = Path.GetDirectoryName(desiredPath) ?? string.Empty;
            string fileName;
            string extension;

            // Preserva a extensão composta para que o arquivo continue válido para o app.
            if (desiredPath.EndsWith(EncryptedTextExtension, StringComparison.OrdinalIgnoreCase))
            {
                extension = EncryptedTextExtension;
                fileName = Path.GetFileName(desiredPath[..^EncryptedTextExtension.Length]);
            }
            else if (desiredPath.EndsWith(PlainTextExtension, StringComparison.OrdinalIgnoreCase))
            {
                extension = PlainTextExtension;
                fileName = Path.GetFileName(desiredPath[..^PlainTextExtension.Length]);
            }
            else
            {
                fileName = Path.GetFileNameWithoutExtension(desiredPath);
                extension = Path.GetExtension(desiredPath);
            }

            for (int index = 1; ; index++)
            {
                string candidate = Path.Combine(directory, $"{fileName} ({index}){extension}");
                if (!File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        internal static string GetAvailableDirectoryPath(string desiredPath)
        {
            if (!Directory.Exists(desiredPath))
            {
                return desiredPath;
            }

            string directory = Path.GetDirectoryName(desiredPath) ?? string.Empty;
            string folderName = Path.GetFileName(desiredPath);

            for (int index = 1; ; index++)
            {
                string candidate = Path.Combine(directory, $"{folderName} ({index})");
                if (!Directory.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        private static string FormatFailureDetails(IReadOnlyList<string> failures)
        {
            if (failures.Count == 0)
            {
                return string.Empty;
            }

            const int maxDetails = 5;
            string details = string.Join(
                Environment.NewLine,
                failures.Take(maxDetails).Select(failure => $"- {failure}"));

            if (failures.Count > maxDetails)
            {
                details += $"{Environment.NewLine}- ... e mais {failures.Count - maxDetails}.";
            }

            return $"{Environment.NewLine}{Environment.NewLine}Detalhes:{Environment.NewLine}{details}";
        }

        private void btnSelectFile_Click(object? sender, EventArgs e)
        {
            using var openFileDialog = new OpenFileDialog
            {
                Filter = "Arquivos CryptoTxt (*.txt;*.txt.enc)|*.txt;*.txt.enc",
                Title = "Selecionar arquivo .txt ou .txt.enc"
            };

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                SetSelectedPath(openFileDialog.FileName);
            }
        }

        private void btnSelectFolder_Click(object? sender, EventArgs e)
        {
            using var folderDialog = new FolderBrowserDialog
            {
                Description = "Selecione uma pasta contendo arquivos .txt ou .txt.enc",
                UseDescriptionForTitle = true
            };

            if (folderDialog.ShowDialog() == DialogResult.OK)
            {
                SetSelectedPath(folderDialog.SelectedPath);
            }
        }

        private void btnEncrypt_Click(object? sender, EventArgs e)
        {
            string path = txtFilePath?.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                MessageBox.Show("Selecione um arquivo .txt ou uma pasta válida.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (Directory.Exists(path))
            {
                EncryptDirectory(path);
                return;
            }

            if (!File.Exists(path))
            {
                MessageBox.Show("O arquivo selecionado não foi encontrado.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!IsPlainTextFile(path))
            {
                MessageBox.Show("Selecione um arquivo .txt para criptografar.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string outputPath = GetAvailablePath(path + ".enc");
                Utils.CryptoUtils.EncryptFile(path, outputPath);
                MessageBox.Show($"Arquivo criptografado com sucesso!\n\nSalvo como: {outputPath}", "CryptoTxt", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao criptografar: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EncryptDirectory(string directoryPath)
        {
            try
            {
                string[] files = Directory.GetFiles(directoryPath, "*.txt", SearchOption.AllDirectories)
                    .Where(f => !f.EndsWith(EncryptedTextExtension, StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                if (files.Length == 0)
                {
                    MessageBox.Show("Nenhum arquivo .txt encontrado na pasta selecionada.", "CryptoTxt", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                int success = 0;
                var failures = new List<string>();

                foreach (string file in files)
                {
                    try
                    {
                        string outputPath = GetAvailablePath(file + ".enc");
                        Utils.CryptoUtils.EncryptFile(file, outputPath);
                        success++;
                    }
                    catch (Exception ex)
                    {
                        failures.Add($"{Path.GetFileName(file)}: {ex.Message}");
                    }
                }

                MessageBox.Show(
                    $"Criptografia em lote concluída!\n\nArquivos criptografados: {success}\nFalhas: {failures.Count}{FormatFailureDetails(failures)}",
                    "CryptoTxt",
                    MessageBoxButtons.OK,
                    failures.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao ler pasta: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDecrypt_Click(object? sender, EventArgs e)
        {
            string path = txtFilePath?.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                MessageBox.Show("Selecione um arquivo .txt.enc ou uma pasta válida.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (Directory.Exists(path))
            {
                DecryptDirectory(path);
                return;
            }

            if (!File.Exists(path))
            {
                MessageBox.Show("O arquivo selecionado não foi encontrado.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!IsEncryptedTextFile(path))
            {
                MessageBox.Show("Selecione um arquivo .txt.enc para descriptografar.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string outputPath = path.Substring(0, path.Length - ".enc".Length);
                outputPath = GetAvailablePath(outputPath);
                Utils.CryptoUtils.DecryptFile(path, outputPath);
                MessageBox.Show($"Arquivo descriptografado com sucesso!\n\nSalvo como: {outputPath}", "CryptoTxt", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception)
            {
                MessageBox.Show("Não foi possível descriptografar. A chave pode estar incorreta ou o arquivo pode ter sido alterado.", "Erro de Chave", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DecryptDirectory(string directoryPath)
        {
            try
            {
                string fullDirectory = Path.GetFullPath(directoryPath);
                string normalizedDirectory = fullDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string[] files = Directory.GetFiles(fullDirectory, "*", SearchOption.AllDirectories);

                if (files.Length == 0)
                {
                    MessageBox.Show("Nenhum arquivo foi encontrado na pasta selecionada.", "CryptoTxt", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                string? parentDirectory = Path.GetDirectoryName(normalizedDirectory);
                string folderName = Path.GetFileName(normalizedDirectory);
                if (string.IsNullOrWhiteSpace(parentDirectory) || string.IsNullOrWhiteSpace(folderName))
                {
                    MessageBox.Show("Selecione uma pasta válida que não seja a raiz de uma unidade.", "CryptoTxt", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string restoredFolderName = folderName.Length > 4
                    && folderName.EndsWith("-cry", StringComparison.OrdinalIgnoreCase)
                        ? folderName[..^4]
                        : $"{folderName}_descriptografada";
                string outputFolder = GetAvailableDirectoryPath(Path.Combine(parentDirectory, restoredFolderName));
                Directory.CreateDirectory(outputFolder);

                int decryptedCount = 0;
                int copiedCount = 0;
                int skippedCount = 0;
                var failures = new List<string>();

                // Descriptografa primeiro para que os arquivos restaurados tenham prioridade
                // caso a pasta também contenha os originais não criptografados.
                foreach (string file in files.Where(IsEncryptedTextFile))
                {
                    try
                    {
                        string relativePath = Path.GetRelativePath(fullDirectory, file);
                        string outputPath = CombineAndValidateOutputPath(outputFolder, RestoreOriginalRelativePath(relativePath));
                        outputPath = GetAvailablePath(outputPath);
                        EnsureOutputDirectory(outputPath);
                        Utils.CryptoUtils.DecryptFile(file, outputPath);
                        decryptedCount++;
                    }
                    catch (Exception ex)
                    {
                        failures.Add($"{Path.GetFileName(file)}: {ex.Message}");
                    }
                }

                foreach (string file in files.Where(f => !IsEncryptedTextFile(f)))
                {
                    try
                    {
                        string relativePath = Path.GetRelativePath(fullDirectory, file);
                        string outputPath = CombineAndValidateOutputPath(outputFolder, RestoreUnencryptedRelativePath(relativePath));
                        EnsureOutputDirectory(outputPath);

                        if (File.Exists(outputPath))
                        {
                            if (FilesAreEqual(file, outputPath))
                            {
                                skippedCount++;
                                continue;
                            }

                            outputPath = GetAvailablePath(outputPath);
                        }

                        File.Copy(file, outputPath, overwrite: false);
                        copiedCount++;
                    }
                    catch (Exception ex)
                    {
                        failures.Add($"{Path.GetFileName(file)}: {ex.Message}");
                    }
                }

                string skippedLine = skippedCount > 0
                    ? $"\nArquivos idênticos já restaurados (ignorados): {skippedCount}"
                    : string.Empty;
                MessageBox.Show(
                    $"Descriptografia em lote concluída!\n\nPasta recriada em:\n{outputFolder}\n\nArquivos descriptografados: {decryptedCount}\nArquivos não criptografados copiados: {copiedCount}{skippedLine}\nFalhas: {failures.Count}{FormatFailureDetails(failures)}",
                    "CryptoTxt",
                    MessageBoxButtons.OK,
                    failures.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao ler pasta: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void EnsureOutputDirectory(string outputPath)
        {
            string? outputDirectory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrWhiteSpace(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }
        }

        private static string CombineAndValidateOutputPath(string rootDirectory, string relativePath)
        {
            string fullRoot = Path.GetFullPath(rootDirectory);
            string candidate = Path.GetFullPath(Path.Combine(fullRoot, relativePath));
            string rootWithSeparator = fullRoot.EndsWith(Path.DirectorySeparatorChar)
                ? fullRoot
                : fullRoot + Path.DirectorySeparatorChar;

            if (!candidate.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("O caminho de destino calculado é inválido.");
            }

            return candidate;
        }

        private static string RestoreOriginalRelativePath(string relativeEncryptedPath)
        {
            string withoutEncryptedExtension = relativeEncryptedPath.EndsWith(".enc", StringComparison.OrdinalIgnoreCase)
                ? relativeEncryptedPath[..^".enc".Length]
                : relativeEncryptedPath;
            return RestoreOriginalRelativePathCore(withoutEncryptedExtension);
        }

        private static string RestoreUnencryptedRelativePath(string relativeFilePath)
        {
            return RestoreOriginalRelativePathCore(relativeFilePath);
        }

        private static string RestoreOriginalRelativePathCore(string relativePath)
        {
            string? directory = Path.GetDirectoryName(relativePath);
            string fileName = Path.GetFileName(relativePath);

            if (string.IsNullOrEmpty(directory))
            {
                return fileName;
            }

            string[] segments = directory.Split(
                new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                StringSplitOptions.None);

            for (int index = 0; index < segments.Length; index++)
            {
                string segment = segments[index];
                if (segment.Length > 4
                    && segment.EndsWith("-cry", StringComparison.OrdinalIgnoreCase))
                {
                    string stripped = segment[..^4];
                    if (!string.IsNullOrWhiteSpace(stripped)
                        && stripped != "."
                        && stripped != ".."
                        && stripped.IndexOfAny(Path.GetInvalidFileNameChars()) < 0)
                    {
                        segments[index] = stripped;
                    }
                }
            }

            return Path.Combine(Path.Combine(segments), fileName);
        }

        private static bool FilesAreEqual(string firstPath, string secondPath)
        {
            var firstInfo = new FileInfo(firstPath);
            var secondInfo = new FileInfo(secondPath);

            if (firstInfo.Length != secondInfo.Length)
            {
                return false;
            }

            using var first = new FileStream(firstPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var second = new FileStream(secondPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            byte[] firstBuffer = new byte[81920];
            byte[] secondBuffer = new byte[81920];

            while (true)
            {
                int firstRead = first.Read(firstBuffer, 0, firstBuffer.Length);
                int secondRead = second.Read(secondBuffer, 0, secondBuffer.Length);

                if (firstRead != secondRead)
                {
                    return false;
                }

                if (firstRead == 0)
                {
                    return true;
                }

                if (!firstBuffer.AsSpan(0, firstRead).SequenceEqual(secondBuffer.AsSpan(0, secondRead)))
                {
                    return false;
                }
            }
        }

        private void btnPreview_Click(object? sender, EventArgs e)
        {
            string path = txtFilePath?.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path) || !IsEncryptedTextFile(path))
            {
                MessageBox.Show("Selecione um arquivo .txt.enc válido para visualizar.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            VisualizarArquivoSelecionado(path);
        }

        private void btnExportKey_Click(object? sender, EventArgs e)
        {
            using var saveFileDialog = new SaveFileDialog
            {
                Filter = "Arquivo de Chave (*.txt)|*.txt",
                Title = "Exportar Chave de Criptografia",
                FileName = "chave_crypto.txt"
            };

            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    Utils.CryptoUtils.ExportKeyAndIV(saveFileDialog.FileName);
                    MessageBox.Show($"Chave exportada com sucesso em:\n{saveFileDialog.FileName}", "Exportar Chave", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erro ao exportar chave: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnImportKey_Click(object? sender, EventArgs e)
        {
            if (Utils.CryptoUtils.IsCustomKeyActive)
            {
                DialogResult confirm = MessageBox.Show(
                    "Desativar a chave personalizada ativa?\n\nOs próximos arquivos serão criptografados com a chave padrão embutida.",
                    "Desativar Chave",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
                if (confirm != DialogResult.Yes)
                {
                    return;
                }

                Utils.CryptoUtils.ClearImportedKeyAndIV();
                UpdateKeyStatusUI();
                MessageBox.Show("Chave personalizada desativada. O programa voltou a usar a chave padrão embutida.", "Chave", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var openFileDialog = new OpenFileDialog
            {
                Filter = "Arquivo de Chave (*.txt)|*.txt",
                Title = "Importar Chave de Criptografia"
            };

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                ImportKeyFromFile(openFileDialog.FileName);
            }
        }

        private void ImportKeyFromFile(string keyFilePath)
        {
            try
            {
                bool ok = Utils.CryptoUtils.ImportKeyAndIVFromFile(keyFilePath);
                if (!ok)
                {
                    throw new Exception("Arquivo de chave inválido. Use somente o padrão CSK3 exportado por CryptoFotos, CryptoMulti ou CryptoTxt.");
                }

                UpdateKeyStatusUI();
                MessageBox.Show("Chave importada com sucesso! Ela será usada para criptografar/descriptografar arquivos até ser desativada.", "Importar Chave", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao importar chave: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool CanAcceptKeyDrop(DragEventArgs e)
        {
            return !Utils.CryptoUtils.IsCustomKeyActive
                && e.Data != null
                && e.Data.GetDataPresent(DataFormats.FileDrop)
                && e.Data.GetData(DataFormats.FileDrop) is string[] files
                && files.Length > 0
                && File.Exists(files[0]);
        }

        private void btnImportKey_DragEnter(object? sender, DragEventArgs e)
        {
            if (CanAcceptKeyDrop(e))
            {
                e.Effect = DragDropEffects.Copy;
                btnImportKey.Text = "Solte a chave";
                btnImportKey.BackColor = System.Drawing.Color.FromArgb(189, 215, 238);
                return;
            }

            e.Effect = DragDropEffects.None;
            UpdateKeyStatusUI();
        }

        private void btnImportKey_DragLeave(object? sender, EventArgs e)
        {
            UpdateKeyStatusUI();
        }

        private void btnImportKey_DragDrop(object? sender, DragEventArgs e)
        {
            UpdateKeyStatusUI();

            if (!CanAcceptKeyDrop(e))
            {
                return;
            }

            if (e.Data!.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
            {
                ImportKeyFromFile(files[0]);
            }
        }

        private void btnGenerateKey_Click(object? sender, EventArgs e)
        {
            if (Utils.CryptoUtils.IsCustomKeyActive)
            {
                DialogResult confirm = MessageBox.Show(
                    "Gerar uma nova chave substituirá a chave personalizada ativa.\n\nSe a chave atual ainda não foi exportada, os arquivos criptografados com ela não poderão ser recuperados. Deseja continuar?",
                    "Gerar Nova Chave",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
                if (confirm != DialogResult.Yes)
                {
                    return;
                }
            }

            byte[]? keyBytes = null;
            byte[]? ivBytes = null;

            try
            {
                (keyBytes, ivBytes) = Utils.CryptoUtils.GenerateNewKeyMaterial();
                Utils.CryptoUtils.ImportKeyAndIV(keyBytes, ivBytes);
                UpdateKeyStatusUI();

                MessageBox.Show(
                    "Nova chave gerada e carregada com sucesso!\n\nLembre-se de clicar em 'Exportar Chave' para salvar o arquivo de chave antes de fechar o programa.",
                    "CryptoTxt",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao gerar chave: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Utils.CryptoUtils.ClearSensitiveBytes(keyBytes);
                Utils.CryptoUtils.ClearSensitiveBytes(ivBytes);
            }
        }

        private void txtFilePath_DragEnter(object? sender, DragEventArgs e)
        {
            e.Effect = e.Data?.GetData(DataFormats.FileDrop) is string[] files
                && files.Length > 0
                && IsSupportedTxtPath(files[0])
                    ? DragDropEffects.Copy
                    : DragDropEffects.None;
        }

        private void txtFilePath_DragDrop(object? sender, DragEventArgs e)
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
            {
                SetSelectedPath(files[0]);
            }
        }

        private void MainForm_DragEnter(object? sender, DragEventArgs e)
        {
            e.Effect = e.Data?.GetData(DataFormats.FileDrop) is string[] files
                && files.Length > 0
                && IsSupportedTxtPath(files[0])
                    ? DragDropEffects.Copy
                    : DragDropEffects.None;
        }

        private void MainForm_DragDrop(object? sender, DragEventArgs e)
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
            {
                SetSelectedPath(files[0]);
            }
        }

        private void VisualizarArquivoSelecionado(string caminho)
        {
            try
            {
                string encrypted = File.ReadAllText(caminho).Trim();
                string plainText = Utils.CryptoUtils.Decrypt(encrypted);
                ShowPreviewForm(Path.GetFileName(caminho), plainText);
            }
            catch (Exception)
            {
                MessageBox.Show($"Erro ao visualizar {Path.GetFileName(caminho)}: a chave pode estar incorreta ou o arquivo pode ter sido alterado.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowPreviewForm(string fileName, string plainText)
        {
            using var previewForm = new Form
            {
                Text = $"Visualização: {fileName}",
                Width = 650,
                Height = 520,
                StartPosition = FormStartPosition.CenterParent,
                Font = new System.Drawing.Font("Segoe UI", 9F)
            };

            var pnlTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 36,
                Padding = new Padding(8, 4, 8, 4)
            };

            int lineCount = plainText.Length == 0 ? 0 : plainText.Split('\n').Length;
            var lblInfo = new Label
            {
                Text = $"Linhas: {lineCount} | Caracteres: {plainText.Length}",
                AutoSize = false,
                Dock = DockStyle.Left,
                Width = 300,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                ForeColor = System.Drawing.Color.DimGray
            };

            var btnCopy = new Button
            {
                Text = "Copiar Conteúdo",
                Dock = DockStyle.Right,
                Width = 140,
                Height = 28
            };
            btnCopy.Click += (s, e) =>
            {
                Clipboard.SetText(plainText.Length > 0 ? plainText : " ");
                MessageBox.Show("Conteúdo copiado para a área de transferência!", "CryptoTxt", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            pnlTop.Controls.Add(lblInfo);
            pnlTop.Controls.Add(btnCopy);

            var textBox = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                Dock = DockStyle.Fill,
                Font = new System.Drawing.Font("Consolas", 10),
                Text = plainText,
                WordWrap = false
            };

            previewForm.Controls.Add(textBox);
            previewForm.Controls.Add(pnlTop);
            previewForm.ShowDialog(this);
        }
    }
}
