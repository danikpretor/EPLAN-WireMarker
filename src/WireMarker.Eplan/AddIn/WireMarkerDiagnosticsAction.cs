using System;
using System.Windows.Forms;
using Eplan.EplApi.ApplicationFramework;
using WireMarker.Core.Diagnostics;
using WireMarker.Eplan.Diagnostics;
using WireMarker.Eplan.Ui;

namespace WireMarker.Eplan.AddIn
{
    /// <summary>
    /// Действие команды «WireMarker → Диагностика». Только читает открытый проект
    /// и показывает локальную диагностическую форму; проект и база не изменяются.
    /// </summary>
    public sealed class WireMarkerDiagnosticsAction : IEplAction
    {
        public bool OnRegister(ref string Name, ref int Ordinal)
        {
            Name = WireMarkerActionNames.Diagnostics;
            Ordinal = 20;
            return true;
        }

        public bool Execute(ActionCallingContext ctx)
        {
            try
            {
                DiagnosticReport report = DiagnosticReportLoader.Load();
                string csvPath = GetParameter(ctx, "csv");
                if (!string.IsNullOrWhiteSpace(csvPath))
                {
                    // Явный параметр действия для автоматизированной выгрузки без показа формы.
                    DiagnosticCsvWriter.WriteToFile(csvPath.Trim(), report);
                    return true;
                }

                using (var form = new DiagnosticsForm(report))
                {
                    form.ShowDialog();
                }

                return true;
            }
            catch (Exception ex)
            {
                try
                {
                    MessageBox.Show(
                        "Ошибка диагностики WireMarker: " + ex.Message,
                        "WireMarker — Диагностика",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                catch
                {
                    // Сообщение не должно приводить к необработанному исключению в EPLAN.
                }

                return false;
            }
        }

        public void GetActionProperties(ref ActionProperties actionProperties)
        {
            // В API 2.9 ActionProperties не предоставляет публичного свойства Description.
        }

        private static string GetParameter(ActionCallingContext ctx, string name)
        {
            try
            {
                if (ctx == null)
                {
                    return null;
                }

                string value = null;
                ctx.GetParameter(name, ref value);
                return value;
            }
            catch
            {
            }

            return null;
        }
    }
}
