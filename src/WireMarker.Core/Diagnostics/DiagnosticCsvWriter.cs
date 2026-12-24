using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace WireMarker.Core.Diagnostics
{
    /// <summary>
    /// Локальная выгрузка диагностической таблицы в CSV UTF-8 (с BOM).
    /// Поля-строки не преобразуются в числа; экранирование по RFC 4180.
    /// </summary>
    public static class DiagnosticCsvWriter
    {
        public const char Delimiter = ';';

        public static readonly string[] Headers =
        {
            "ID соединения",
            "Тип представления",
            "Лист",
            "Откуда: лист",
            "Куда: лист",
            "Откуда: устройство",
            "Откуда: вывод",
            "Откуда: потенциал",
            "Откуда: монтажное место",
            "Откуда: место установки",
            "Откуда: вид по NR-01",
            "Куда: устройство",
            "Куда: вывод",
            "Куда: потенциал",
            "Куда: монтажное место",
            "Куда: место установки",
            "Куда: вид по NR-01",
            "Точек определения",
            "Обозначения в точках определения",
            "Ручной ввод в точках определения",
            "Защита от записи в точках определения",
            "Действующее обозначение",
            "Цвет/номер провода",
            "Графический цвет линии",
            "Сечение",
            "Артикул",
            "Защита соединения от записи",
            "Диагностика"
        };

        public static void WriteToFile(string path, DiagnosticReport report)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Путь к файлу CSV не задан.", nameof(path));
            }

            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            using (var writer = new StreamWriter(path, false, new UTF8Encoding(true)))
            {
                Write(report, writer);
            }
        }

        public static void Write(DiagnosticReport report, TextWriter writer)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            writer.Write(FormatLine(Headers));
            foreach (DiagnosticTableRow row in report.Rows)
            {
                writer.Write(FormatLine(BuildRowFields(row)));
            }

            foreach (SnapshotDiagnostic diagnostic in report.Diagnostics)
            {
                if (diagnostic != null && diagnostic.ConnectionId == null)
                {
                    var fields = new string[Headers.Length];
                    for (int i = 0; i < fields.Length; i++)
                    {
                        fields[i] = string.Empty;
                    }

                    fields[fields.Length - 1] = diagnostic.Code + ": " + diagnostic.Message;
                    writer.Write(FormatLine(fields));
                }
            }
        }

        public static string Escape(string value)
        {
            value = value ?? string.Empty;
            bool needsQuotes = value.IndexOf('"') >= 0
                || value.IndexOf(Delimiter) >= 0
                || value.IndexOf('\r') >= 0
                || value.IndexOf('\n') >= 0;

            if (!needsQuotes)
            {
                return value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static string[] BuildRowFields(DiagnosticTableRow row)
        {
            return new[]
            {
                row.ConnectionId,
                row.RepresentationType,
                row.PageName,
                row.StartPageName,
                row.EndPageName,
                row.StartDevice,
                row.StartPin,
                row.StartPotential,
                row.StartMountingLocation,
                row.StartInstallationSite,
                row.StartPlaceKind,
                row.EndDevice,
                row.EndPin,
                row.EndPotential,
                row.EndMountingLocation,
                row.EndInstallationSite,
                row.EndPlaceKind,
                row.DefinitionPointCount,
                row.DefinitionPointDesignations,
                row.DefinitionPointManualFlags,
                row.DefinitionPointWriteProtected,
                row.Designation,
                row.WireColorNumber,
                row.GraphicalLineColor,
                row.CrossSection,
                row.Articles,
                row.IsWriteProtected,
                row.Diagnostics
            };
        }

        private static string FormatLine(IList<string> fields)
        {
            var builder = new StringBuilder();
            for (int i = 0; i < fields.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(Delimiter);
                }

                builder.Append(Escape(fields[i]));
            }

            builder.Append("\r\n");
            return builder.ToString();
        }
    }
}
