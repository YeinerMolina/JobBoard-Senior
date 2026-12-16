using System;
using System.IO;

namespace JobBoard.Tests.Support
{
    internal static class RepositoryFiles
    {
        // Se leen del repositorio para no copiar la cadena de conexión a la carpeta de compilación.
        public static string GetPath(string relativePath)
        {
            var folder = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (folder != null && !File.Exists(Path.Combine(folder.FullName, "scripts.sql")))
                folder = folder.Parent;

            if (folder == null)
                throw new InvalidOperationException("No se encontró la raíz del repositorio (scripts.sql).");

            return Path.Combine(folder.FullName, relativePath);
        }
    }
}
