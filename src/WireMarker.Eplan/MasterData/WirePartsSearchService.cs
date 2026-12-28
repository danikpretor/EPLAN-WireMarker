using System;
using System.Collections.Generic;
using System.Text;
using Eplan.EplApi.MasterData;

namespace WireMarker.Eplan.MasterData
{
    public sealed class PartSearchRow
    {
        public string PartNumber { get; set; }
        public string Variant { get; set; }
        public string Manufacturer { get; set; }
        public string OrderNumber { get; set; }
        public string TypeNumber { get; set; }
        public string Color { get; set; }
        public string CrossSection { get; set; }
        public string WireType { get; set; }
        public string Description { get; set; }
    }

    public sealed class PartsSearchResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public IList<PartSearchRow> Rows { get; set; }
    }

    /// <summary>
    /// Ограниченный поиск монтажного провода (ProductSubGroup ElectricalWire, код 100)
    /// в подключённой базе изделий EPLAN. Только чтение, без изменения базы.
    /// Фильтр по группе изделий выполняется запросом к базе, а не перебором всех изделий.
    /// </summary>
    public static class WirePartsSearchService
    {
        public const int DefaultLimit = 50;
        public const int MaxLimit = 200;
        public const int MaxScanned = 500;

        private const string WireFilter = "productsubgroup='100'";
        private const string NoWirePartsMessage =
            "Монтажные провода (ProductSubGroup ElectricalWire) не найдены в подключённой базе.";

        public static PartsSearchResult Search(string query, int limit)
        {
            if (limit <= 0)
            {
                limit = DefaultLimit;
            }

            if (limit > MaxLimit)
            {
                limit = MaxLimit;
            }

            query = (query ?? string.Empty).Trim();
            MDPartsDatabase database = null;
            try
            {
                var management = new MDPartsManagement();
                database = management.OpenDatabase();
                if (database == null || !database.IsOpen)
                {
                    return Failure("База изделий недоступна или не настроена.");
                }

                MDPart[] parts = database.GetParts(WireFilter);
                if (parts == null)
                {
                    return Failure("База изделий не вернула список монтажных проводов.");
                }

                if (parts.Length == 0)
                {
                    return new PartsSearchResult
                    {
                        Success = true,
                        Message = NoWirePartsMessage,
                        Rows = new List<PartSearchRow>()
                    };
                }

                var rows = new List<PartSearchRow>();
                int scanned = 0;
                bool scanLimited = false;
                foreach (MDPart part in parts)
                {
                    if (rows.Count >= limit)
                    {
                        break;
                    }

                    if (part == null)
                    {
                        continue;
                    }

                    if (scanned >= MaxScanned)
                    {
                        scanLimited = true;
                        break;
                    }

                    scanned++;
                    if (!string.IsNullOrEmpty(query)
                        && !Contains(SafePartNumber(part), query)
                        && !Contains(SafeVariant(part), query))
                    {
                        // Для запроса не по артикулу проверяем остальные поля только у проводов.
                        PartSearchRow probe = ReadRow(part);
                        if (!Matches(probe, query))
                        {
                            continue;
                        }

                        rows.Add(probe);
                        continue;
                    }

                    rows.Add(ReadRow(part));
                }

                string message = rows.Count == 0
                    ? "По запросу монтажные провода не найдены."
                    : string.Format(
                        "Показано: {0} (лимит {1}).{2}",
                        rows.Count,
                        limit,
                        scanLimited ? " Просмотрено не более " + MaxScanned + " проводов." : string.Empty);
                return new PartsSearchResult
                {
                    Success = true,
                    Message = message,
                    Rows = rows
                };
            }
            catch (Exception ex)
            {
                return Failure("База изделий недоступна: " + ex.Message);
            }
            finally
            {
                if (database != null)
                {
                    try
                    {
                        database.Dispose();
                    }
                    catch
                    {
                    }
                }
            }
        }

        private static PartSearchRow ReadRow(MDPart part)
        {
            MDPartsDatabaseItemPropertyList properties = part.Properties;
            string color = ReadString(() => properties.ARTICLE_COLOR);
            string crossSection = ReadString(() => properties.ARTICLE_WIRECROSSSECTION_AND_DIAMETER);
            string crossSectionUnit = ReadString(() => properties.ARTICLE_WIRECROSSSECTION_UNIT);
            if (!string.IsNullOrEmpty(crossSectionUnit))
            {
                crossSection = string.IsNullOrEmpty(crossSection)
                    ? crossSectionUnit
                    : crossSection + " " + crossSectionUnit;
            }

            string manufacturer = ReadString(() => properties.ARTICLE_MANUFACTURER_NAME);
            if (string.IsNullOrEmpty(manufacturer))
            {
                manufacturer = ReadString(() => properties.ARTICLE_MANUFACTURER);
            }

            var description = new StringBuilder();
            AppendDescription(description, ReadString(() => properties.ARTICLE_DESCR1));
            AppendDescription(description, ReadString(() => properties.ARTICLE_DESCR2));
            AppendDescription(description, ReadString(() => properties.ARTICLE_DESCR3));

            return new PartSearchRow
            {
                PartNumber = SafePartNumber(part),
                Variant = SafeVariant(part),
                Manufacturer = manufacturer,
                OrderNumber = ReadString(() => properties.ARTICLE_ORDERNR),
                TypeNumber = ReadString(() => properties.ARTICLE_TYPENR),
                Color = color,
                CrossSection = crossSection,
                WireType = ReadString(() => properties.ARTICLE_WIRETYPE),
                Description = description.ToString()
            };
        }

        private static bool Matches(PartSearchRow row, string query)
        {
            if (string.IsNullOrEmpty(query))
            {
                return true;
            }

            return Contains(row.PartNumber, query)
                || Contains(row.Variant, query)
                || Contains(row.Manufacturer, query)
                || Contains(row.OrderNumber, query)
                || Contains(row.TypeNumber, query)
                || Contains(row.Color, query)
                || Contains(row.CrossSection, query)
                || Contains(row.WireType, query)
                || Contains(row.Description, query);
        }

        private static bool Contains(string value, string query)
        {
            return !string.IsNullOrEmpty(value)
                && value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string ReadString(Func<MDPropertyValue> getter)
        {
            try
            {
                MDPropertyValue value = getter();
                if (value == null || value.IsEmpty)
                {
                    return string.Empty;
                }

                return value.ToString() ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string SafePartNumber(MDPart part)
        {
            try
            {
                return part.PartNr ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string SafeVariant(MDPart part)
        {
            try
            {
                return part.Variant ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static void AppendDescription(StringBuilder builder, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            if (builder.Length > 0)
            {
                builder.Append(" ");
            }

            builder.Append(value);
        }

        private static PartsSearchResult Failure(string message)
        {
            return new PartsSearchResult
            {
                Success = false,
                Message = message,
                Rows = new List<PartSearchRow>()
            };
        }
    }
}
