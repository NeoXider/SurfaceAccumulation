using System;

namespace SurfaceTool.Installers
{
    /// <summary>Defines structured logging for application boundaries.</summary>
    public interface ILogger
    {
        void Info(string feature, string operation, string message, string properties = null);

        void Warning(string feature, string operation, string message, string properties = null);

        void Error(
            string feature,
            string operation,
            string message,
            Exception exception = null,
            string properties = null);
    }
}
