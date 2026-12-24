using System;

namespace WireMarker.Core.Diagnostics
{
    /// <summary>Диагностическое сообщение, возникшее при чтении снимка проекта.</summary>
    public sealed class SnapshotDiagnostic
    {
        public SnapshotDiagnostic(
            SnapshotDiagnosticCode code,
            DiagnosticSeverity severity,
            string message,
            string connectionId = null,
            string field = null)
        {
            Code = code;
            Severity = severity;
            Message = message ?? string.Empty;
            ConnectionId = string.IsNullOrEmpty(connectionId) ? null : connectionId;
            Field = string.IsNullOrEmpty(field) ? null : field;
        }

        /// <summary>Код диагностики.</summary>
        public SnapshotDiagnosticCode Code { get; private set; }

        /// <summary>Важность сообщения.</summary>
        public DiagnosticSeverity Severity { get; private set; }

        /// <summary>Текст сообщения для инженера или протокола.</summary>
        public string Message { get; private set; }

        /// <summary>Идентификатор соединения, к которому относится сообщение; null — для общего сообщения.</summary>
        public string ConnectionId { get; private set; }

        /// <summary>Имя поля или операции, при чтении которых возникла диагностика.</summary>
        public string Field { get; private set; }

        public override string ToString()
        {
            string scope = ConnectionId == null ? "project" : "connection " + ConnectionId;
            string field = Field == null ? string.Empty : " [" + Field + "]";
            return string.Format("{0} {1}{2} ({3}): {4}", Severity, Code, field, scope, Message);
        }
    }
}
