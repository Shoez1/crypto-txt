using CryptoTxt.Utils;

namespace CryptoTxt
{
    internal static class AppInfo
    {
        public static string Version => LoginConfigurationLoader.LoadVersionFromEmbeddedResource();
    }
}
