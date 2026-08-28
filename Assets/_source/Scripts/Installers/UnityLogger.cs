using System;
using UnityEngine;

namespace SurfaceTool.Installers
{
    /// <summary>Writes structured application events to the Unity console.</summary>
    public sealed class UnityLogger : ILogger
    {
        public void Info(string feature, string operation, string message, string properties = null)
        {
            Debug.Log(Format(feature, operation, message, properties));
        }

        public void Warning(string feature, string operation, string message, string properties = null)
        {
            Debug.LogWarning(Format(feature, operation, message, properties));
        }

        public void Error(
            string feature,
            string operation,
            string message,
            Exception exception = null,
            string properties = null)
        {
            var formatted = Format(feature, operation, message, properties);
            if (exception != null)
            {
                formatted = string.Concat(
                    formatted,
                    " | exceptionType=",
                    exception.GetType().Name,
                    Environment.NewLine,
                    exception.ToString());
            }

            Debug.LogError(formatted);
        }

        private static string Format(string feature, string operation, string message, string properties)
        {
            var prefix = string.Concat(
                "[SurfaceTool][",
                Normalize(feature),
                "][",
                Normalize(operation),
                "] ",
                message ?? string.Empty);
            return string.IsNullOrWhiteSpace(properties)
                ? prefix
                : string.Concat(prefix, " | ", properties);
        }

        private static string Normalize(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "Unknown" : value;
        }
    }
}
