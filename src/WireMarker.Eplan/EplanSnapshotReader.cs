using System;
using System.Collections.Generic;
using System.Globalization;
using Eplan.EplApi.DataModel;
using WireMarker.Core.Diagnostics;
using WireMarker.Core.Snapshot;

namespace WireMarker.Eplan
{
    /// <summary>
    /// Адаптер чтения открытого проекта EPLAN 2.9 в независимый снимок WireMarker.
    /// Только читает данные: не изменяет проект, соединения, точки определения и базу изделий.
    /// </summary>
    public sealed class EplanSnapshotReader
    {
        /// <summary>
        /// Пытается прочитать текущий открытый проект. Возвращает false с причиной,
        /// если проекта нет, произошла ошибка чтения или не удалось получить список соединений
        /// (статус снимка Failed). При статусе Partial снимок возвращается с прочитанной частью
        /// и явным признаком <see cref="ProjectSnapshot.ReadStatus"/>; при ошибке отдельного
        /// поля статус остаётся Complete, а поле становится недоступным с записью в диагностике.
        /// </summary>
        public bool TryReadCurrentProject(out ProjectSnapshot snapshot, out string error)
        {
            snapshot = null;
            error = null;

            ProjectManager manager = null;
            try
            {
                manager = new ProjectManager();
                Project project = manager.CurrentProject;
                if (project == null)
                {
                    error = "Нет открытого проекта EPLAN.";
                    return false;
                }

                ProjectSnapshot result = Read(project);
                if (result.ReadStatus == SnapshotReadStatus.Failed)
                {
                    error = FindFailureReason(result)
                        ?? "Не удалось получить список соединений проекта EPLAN.";
                    return false;
                }

                snapshot = result;
                return true;
            }
            catch (Exception ex)
            {
                error = "Не удалось прочитать текущий проект EPLAN: " + ex.Message;
                return false;
            }
            finally
            {
                if (manager != null)
                {
                    try
                    {
                        manager.Dispose();
                    }
                    catch
                    {
                        // Освобождение менеджера не должно скрывать исходную ошибку чтения.
                    }
                }
            }
        }

        /// <summary>
        /// Формирует снимок указанного проекта. Объекты EPLAN в снимке не сохраняются.
        /// Ошибка получения списка соединений даёт статус Failed, прерванный обход — Partial,
        /// ошибка отдельного поля сохраняет остальные данные и диагностику при статусе Complete.
        /// </summary>
        public ProjectSnapshot Read(Project project)
        {
            if (project == null)
            {
                throw new ArgumentNullException(nameof(project));
            }

            var diagnostics = new List<SnapshotDiagnostic>();

            SnapshotValue<string> projectName = Read(
                () => project.ProjectName ?? string.Empty,
                "Project.ProjectName",
                null,
                SnapshotDiagnosticCode.ProjectUnavailable,
                diagnostics);
            SnapshotValue<string> projectFullName = Read(
                () => project.ProjectFullName ?? string.Empty,
                "Project.ProjectFullName",
                null,
                SnapshotDiagnosticCode.ProjectUnavailable,
                diagnostics);
            SnapshotValue<bool?> isReadOnly = Read(
                () => (bool?)project.IsReadOnly,
                "Project.IsReadOnly",
                null,
                SnapshotDiagnosticCode.ProjectUnavailable,
                diagnostics);

            return ProjectSnapshotBuilder.Collect(
                projectName,
                projectFullName,
                isReadOnly,
                () => GetConnectionSequence(project, diagnostics),
                diagnostics);
        }

        private static IEnumerable<ConnectionSnapshot> GetConnectionSequence(
            Project project,
            List<SnapshotDiagnostic> diagnostics)
        {
            // Получение списка выполняется до начала обхода: его ошибка должна дать статус Failed,
            // а не быть принятой за прерванный обход Partial.
            var finder = new DMObjectsFinder(project);
            Connection[] rawConnections = finder.GetConnections(null);

            // null от SDK означает отсутствие списка, а не пустой проект:
            // ProjectSnapshotBuilder.Collect получит null и вернёт статус Failed.
            // Пустой массив — это успешный Complete с 0 соединений.
            if (rawConnections == null)
            {
                return null;
            }

            return MapConnections(rawConnections, diagnostics);
        }

        private static IEnumerable<ConnectionSnapshot> MapConnections(
            Connection[] rawConnections,
            List<SnapshotDiagnostic> diagnostics)
        {
            foreach (Connection connection in rawConnections)
            {
                if (connection == null)
                {
                    continue;
                }

                RawConnectionData raw = ReadRawConnection(connection, diagnostics);
                yield return EplanSnapshotMapper.MapConnection(raw);
            }
        }

        private static RawConnectionData ReadRawConnection(
            Connection connection,
            List<SnapshotDiagnostic> diagnostics)
        {
            string connectionId = string.Empty;
            try
            {
                connectionId = connection.ObjectIdentifier.ToString(CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                diagnostics.Add(new SnapshotDiagnostic(
                    SnapshotDiagnosticCode.ConnectionFieldUnavailable,
                    DiagnosticSeverity.Warning,
                    "Не удалось прочитать идентификатор соединения: " + ex.Message,
                    null,
                    "Connection.ObjectIdentifier"));
            }

            var raw = new RawConnectionData();
            raw.Id = connectionId;
            raw.RepresentationType = Read(
                () => connection.RepresentationType.ToString(),
                "Connection.RepresentationType",
                connectionId,
                SnapshotDiagnosticCode.ConnectionFieldUnavailable,
                diagnostics);
            raw.PageName = Read(
                () => connection.Page == null ? string.Empty : (connection.Page.Name ?? string.Empty),
                "Connection.Page.Name",
                connectionId,
                SnapshotDiagnosticCode.ConnectionFieldUnavailable,
                diagnostics);
            raw.Designation = Read(
                () => ToText(connection.Properties.CONNECTION_DESIGNATION),
                "Connection.CONNECTION_DESIGNATION",
                connectionId,
                SnapshotDiagnosticCode.ConnectionFieldUnavailable,
                diagnostics);
            raw.WireColorNumber = Read(
                () => ToText(connection.Properties.CONNECTION_WIRENUMBER),
                "Connection.CONNECTION_WIRENUMBER",
                connectionId,
                SnapshotDiagnosticCode.ConnectionFieldUnavailable,
                diagnostics);
            raw.GraphicalLineColor = Read(
                () => ToText(connection.Properties.CONNECTION_ACL_COLOR),
                "Connection.CONNECTION_ACL_COLOR",
                connectionId,
                SnapshotDiagnosticCode.ConnectionFieldUnavailable,
                diagnostics);
            raw.CrossSectionValue = Read(
                () => ToNullableDouble(connection.Properties.CONNECTION_WIRECROSSSECTION),
                "Connection.CONNECTION_WIRECROSSSECTION",
                connectionId,
                SnapshotDiagnosticCode.ConnectionFieldUnavailable,
                diagnostics);
            raw.CrossSectionUnit = Read(
                () => ToText(connection.Properties.CONNECTION_WIRECROSSSECTION_UNIT),
                "Connection.CONNECTION_WIRECROSSSECTION_UNIT",
                connectionId,
                SnapshotDiagnosticCode.ConnectionFieldUnavailable,
                diagnostics);
            raw.IsWriteProtected = Read(
                () => (bool?)connection.WriteProtected,
                "Connection.WriteProtected",
                connectionId,
                SnapshotDiagnosticCode.ConnectionFieldUnavailable,
                diagnostics);
            raw.Start = ReadStartPin(connection, connectionId, diagnostics);
            raw.End = ReadEndPin(connection, connectionId, diagnostics);
            raw.DefinitionPoints = ReadDefinitionPoints(connection, connectionId, diagnostics);
            raw.PotentialDefinitions = ReadPotentialDefinitions(connection, connectionId, diagnostics);
            raw.Articles = ReadArticles(connection, connectionId, diagnostics);
            return raw;
        }

        private static SnapshotValue<RawEndpointData> ReadStartPin(
            Connection connection,
            string connectionId,
            List<SnapshotDiagnostic> diagnostics)
        {
            try
            {
                Pin pin = connection.StartPin;
                if (pin == null)
                {
                    diagnostics.Add(new SnapshotDiagnostic(
                        SnapshotDiagnosticCode.StartPinUnavailable,
                        DiagnosticSeverity.Warning,
                        "У соединения отсутствует начальный вывод (StartPin).",
                        connectionId,
                        "Connection.StartPin"));
                    return SnapshotValue<RawEndpointData>.Unavailable();
                }

                return SnapshotValue<RawEndpointData>.Available(
                    ReadEndpoint(pin, "StartPin", connectionId, diagnostics));
            }
            catch (Exception ex)
            {
                diagnostics.Add(new SnapshotDiagnostic(
                    SnapshotDiagnosticCode.StartPinUnavailable,
                    DiagnosticSeverity.Warning,
                    "Не удалось прочитать начальный вывод: " + ex.Message,
                    connectionId,
                    "Connection.StartPin"));
                return SnapshotValue<RawEndpointData>.Unavailable();
            }
        }

        private static SnapshotValue<RawEndpointData> ReadEndPin(
            Connection connection,
            string connectionId,
            List<SnapshotDiagnostic> diagnostics)
        {
            try
            {
                Pin pin = connection.EndPin;
                if (pin == null)
                {
                    diagnostics.Add(new SnapshotDiagnostic(
                        SnapshotDiagnosticCode.EndPinUnavailable,
                        DiagnosticSeverity.Warning,
                        "У соединения отсутствует конечный вывод (EndPin).",
                        connectionId,
                        "Connection.EndPin"));
                    return SnapshotValue<RawEndpointData>.Unavailable();
                }

                return SnapshotValue<RawEndpointData>.Available(
                    ReadEndpoint(pin, "EndPin", connectionId, diagnostics));
            }
            catch (Exception ex)
            {
                diagnostics.Add(new SnapshotDiagnostic(
                    SnapshotDiagnosticCode.EndPinUnavailable,
                    DiagnosticSeverity.Warning,
                    "Не удалось прочитать конечный вывод: " + ex.Message,
                    connectionId,
                    "Connection.EndPin"));
                return SnapshotValue<RawEndpointData>.Unavailable();
            }
        }

        private static RawEndpointData ReadEndpoint(
            Pin pin,
            string endLabel,
            string connectionId,
            List<SnapshotDiagnostic> diagnostics)
        {
            string prefix = endLabel + ".";
            var raw = new RawEndpointData();
            raw.PinDesignation = Read(
                () => pin.Designation ?? string.Empty,
                prefix + "Designation",
                connectionId,
                SnapshotDiagnosticCode.EndpointFieldUnavailable,
                diagnostics);
            raw.PinName = Read(
                () => pin.Name ?? string.Empty,
                prefix + "Name",
                connectionId,
                SnapshotDiagnosticCode.EndpointFieldUnavailable,
                diagnostics);
            raw.ConnectionPointType = Read(
                () => pin.Type.ToString(),
                prefix + "Type",
                connectionId,
                SnapshotDiagnosticCode.EndpointFieldUnavailable,
                diagnostics);
            raw.SignalKind = Read(
                () => pin.Signal.ToString(),
                prefix + "Signal",
                connectionId,
                SnapshotDiagnosticCode.EndpointFieldUnavailable,
                diagnostics);
            raw.PotentialKind = Read(
                () => MapPotential(pin.Potential),
                prefix + "Potential",
                connectionId,
                SnapshotDiagnosticCode.EndpointFieldUnavailable,
                diagnostics);

            Function parent = null;
            bool parentReadSucceeded = false;
            try
            {
                parent = pin.ParentFunction;
                parentReadSucceeded = true;
            }
            catch (Exception ex)
            {
                diagnostics.Add(new SnapshotDiagnostic(
                    SnapshotDiagnosticCode.EndpointFieldUnavailable,
                    DiagnosticSeverity.Warning,
                    "Не удалось прочитать устройство вывода: " + ex.Message,
                    connectionId,
                    prefix + "ParentFunction"));
            }

            if (parentReadSucceeded && parent == null)
            {
                diagnostics.Add(new SnapshotDiagnostic(
                    SnapshotDiagnosticCode.EndpointFieldUnavailable,
                    DiagnosticSeverity.Warning,
                    "У вывода отсутствует родительская функция (устройство).",
                    connectionId,
                    prefix + "ParentFunction"));
            }
            else if (parent != null)
            {
                raw.DeviceTag = Read(
                    () => ToText(parent.Properties.FUNC_DEVICETAG_FULLNAME),
                    prefix + "ParentFunction.FUNC_DEVICETAG_FULLNAME",
                    connectionId,
                    SnapshotDiagnosticCode.EndpointFieldUnavailable,
                    diagnostics);
                raw.InstallationSite = Read(
                    () => ToText(parent.Properties.DESIGNATION_FULLPLACEOFINSTALLATION_WITHPREFIX),
                    prefix + "ParentFunction.DESIGNATION_FULLPLACEOFINSTALLATION_WITHPREFIX",
                    connectionId,
                    SnapshotDiagnosticCode.InstallationPlaceUnavailable,
                    diagnostics);
                raw.MountingLocation = Read(
                    () => ToText(parent.Properties.DESIGNATION_FULLLOCATION_WITHPREFIX),
                    prefix + "ParentFunction.DESIGNATION_FULLLOCATION_WITHPREFIX",
                    connectionId,
                    SnapshotDiagnosticCode.InstallationPlaceUnavailable,
                    diagnostics);
                raw.PageName = Read(
                    () => parent.Page == null ? string.Empty : (parent.Page.Name ?? string.Empty),
                    prefix + "ParentFunction.Page.Name",
                    connectionId,
                    SnapshotDiagnosticCode.EndpointFieldUnavailable,
                    diagnostics);
            }

            return raw;
        }

        private static SnapshotValue<IReadOnlyList<ConnectionDefinitionPointSnapshot>> ReadDefinitionPoints(
            Connection connection,
            string connectionId,
            List<SnapshotDiagnostic> diagnostics)
        {
            try
            {
                var result = new List<ConnectionDefinitionPointSnapshot>();
                ConnectionDefinitionPoint[] points = connection.ConnectionDefPoints;
                if (points != null)
                {
                    foreach (ConnectionDefinitionPoint point in points)
                    {
                        if (point != null)
                        {
                            result.Add(ReadDefinitionPoint(point, connectionId, diagnostics));
                        }
                    }
                }

                return SnapshotList.Available<ConnectionDefinitionPointSnapshot>(result);
            }
            catch (Exception ex)
            {
                diagnostics.Add(new SnapshotDiagnostic(
                    SnapshotDiagnosticCode.DefinitionPointsUnavailable,
                    DiagnosticSeverity.Warning,
                    "Не удалось прочитать точки определения соединения: " + ex.Message,
                    connectionId,
                    "Connection.ConnectionDefPoints"));
                return SnapshotList.Unavailable<ConnectionDefinitionPointSnapshot>();
            }
        }

        private static ConnectionDefinitionPointSnapshot ReadDefinitionPoint(
            ConnectionDefinitionPoint point,
            string connectionId,
            List<SnapshotDiagnostic> diagnostics)
        {
            string id = string.Empty;
            try
            {
                id = point.ObjectIdentifier.ToString(CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                diagnostics.Add(new SnapshotDiagnostic(
                    SnapshotDiagnosticCode.DefinitionPointFieldUnavailable,
                    DiagnosticSeverity.Warning,
                    "Не удалось прочитать идентификатор точки определения: " + ex.Message,
                    connectionId,
                    "CDP.ObjectIdentifier"));
            }

            SnapshotValue<string> designation = Read(
                () => ToText(point.Properties.CONNECTION_DESIGNATION),
                "CDP.CONNECTION_DESIGNATION",
                connectionId,
                SnapshotDiagnosticCode.DefinitionPointFieldUnavailable,
                diagnostics);
            SnapshotValue<bool?> isManual = Read(
                () => ToNullableBool(point.Properties.CDP_SET_AS_MANUAL),
                "CDP.CDP_SET_AS_MANUAL",
                connectionId,
                SnapshotDiagnosticCode.DefinitionPointFieldUnavailable,
                diagnostics);
            SnapshotValue<bool?> isWriteProtected = Read(
                () => (bool?)point.WriteProtected,
                "CDP.WriteProtected",
                connectionId,
                SnapshotDiagnosticCode.DefinitionPointFieldUnavailable,
                diagnostics);
            SnapshotValue<string> pageName = Read(
                () => point.Page == null ? string.Empty : (point.Page.Name ?? string.Empty),
                "CDP.Page.Name",
                connectionId,
                SnapshotDiagnosticCode.DefinitionPointFieldUnavailable,
                diagnostics);

            return new ConnectionDefinitionPointSnapshot(id, designation, isManual, isWriteProtected, pageName);
        }

        private static SnapshotValue<IReadOnlyList<PotentialDefinitionSnapshot>> ReadPotentialDefinitions(
            Connection connection,
            string connectionId,
            List<SnapshotDiagnostic> diagnostics)
        {
            try
            {
                var result = new List<PotentialDefinitionSnapshot>();
                PotentialDefinition[] definitions = connection.PotentialDefinitions;
                if (definitions != null)
                {
                    foreach (PotentialDefinition definition in definitions)
                    {
                        if (definition == null)
                        {
                            continue;
                        }

                        SnapshotValue<string> name = Read(
                            () => definition.PotentialName ?? string.Empty,
                            "PotentialDefinition.PotentialName",
                            connectionId,
                            SnapshotDiagnosticCode.PotentialDefinitionFieldUnavailable,
                            diagnostics);
                        SnapshotValue<string> signalName = Read(
                            () => definition.SignalName ?? string.Empty,
                            "PotentialDefinition.SignalName",
                            connectionId,
                            SnapshotDiagnosticCode.PotentialDefinitionFieldUnavailable,
                            diagnostics);
                        SnapshotValue<string> rawType = Read(
                            () => ToText(definition.Properties.POTENTIAL_TYPE),
                            "PotentialDefinition.POTENTIAL_TYPE",
                            connectionId,
                            SnapshotDiagnosticCode.PotentialDefinitionFieldUnavailable,
                            diagnostics);
                        result.Add(new PotentialDefinitionSnapshot(name, signalName, rawType));
                    }
                }

                return SnapshotList.Available<PotentialDefinitionSnapshot>(result);
            }
            catch (Exception ex)
            {
                diagnostics.Add(new SnapshotDiagnostic(
                    SnapshotDiagnosticCode.PotentialDefinitionsUnavailable,
                    DiagnosticSeverity.Warning,
                    "Не удалось прочитать определения потенциалов: " + ex.Message,
                    connectionId,
                    "Connection.PotentialDefinitions"));
                return SnapshotList.Unavailable<PotentialDefinitionSnapshot>();
            }
        }

        private static SnapshotValue<IReadOnlyList<ArticleReferenceSnapshot>> ReadArticles(
            Connection connection,
            string connectionId,
            List<SnapshotDiagnostic> diagnostics)
        {
            try
            {
                var result = new List<ArticleReferenceSnapshot>();
                ArticleReference[] references = connection.ArticleReferences;
                if (references != null)
                {
                    foreach (ArticleReference reference in references)
                    {
                        if (reference == null)
                        {
                            continue;
                        }

                        SnapshotValue<string> partNumber = Read(
                            () => reference.PartNr ?? string.Empty,
                            "ArticleReference.PartNr",
                            connectionId,
                            SnapshotDiagnosticCode.ArticleFieldUnavailable,
                            diagnostics);
                        SnapshotValue<string> variant = Read(
                            () => reference.VariantNr ?? string.Empty,
                            "ArticleReference.VariantNr",
                            connectionId,
                            SnapshotDiagnosticCode.ArticleFieldUnavailable,
                            diagnostics);
                        SnapshotValue<string> manufacturer = Read(
                            () => ToText(reference.Properties.ARTICLE_MANUFACTURER),
                            "ArticleReference.ARTICLE_MANUFACTURER",
                            connectionId,
                            SnapshotDiagnosticCode.ArticleFieldUnavailable,
                            diagnostics);
                        result.Add(new ArticleReferenceSnapshot(partNumber, variant, manufacturer));
                    }
                }

                return SnapshotList.Available<ArticleReferenceSnapshot>(result);
            }
            catch (Exception ex)
            {
                diagnostics.Add(new SnapshotDiagnostic(
                    SnapshotDiagnosticCode.ArticlesUnavailable,
                    DiagnosticSeverity.Warning,
                    "Не удалось прочитать ссылки на изделия: " + ex.Message,
                    connectionId,
                    "Connection.ArticleReferences"));
                return SnapshotList.Unavailable<ArticleReferenceSnapshot>();
            }
        }

        private static string FindFailureReason(ProjectSnapshot snapshot)
        {
            foreach (SnapshotDiagnostic diagnostic in snapshot.Diagnostics)
            {
                if (diagnostic.Severity == DiagnosticSeverity.Error
                    && diagnostic.Code == SnapshotDiagnosticCode.ConnectionsReadFailed)
                {
                    return diagnostic.Message;
                }
            }

            return null;
        }

        private static SnapshotValue<T> Read<T>(
            Func<T> getter,
            string field,
            string connectionId,
            SnapshotDiagnosticCode code,
            List<SnapshotDiagnostic> diagnostics)
        {
            try
            {
                return SnapshotValue<T>.Available(getter());
            }
            catch (Exception ex)
            {
                diagnostics.Add(new SnapshotDiagnostic(
                    code,
                    DiagnosticSeverity.Warning,
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "Не удалось прочитать {0}: {1}",
                        field,
                        ex.Message),
                    connectionId,
                    field));
                return SnapshotValue<T>.Unavailable();
            }
        }

        private static string ToText(PropertyValue value)
        {
            if (value == null)
            {
                throw new InvalidOperationException("Свойство отсутствует.");
            }

            if (value.IsEmpty)
            {
                return string.Empty;
            }

            return value.ToString() ?? string.Empty;
        }

        private static double? ToNullableDouble(PropertyValue value)
        {
            if (value == null)
            {
                throw new InvalidOperationException("Свойство отсутствует.");
            }

            if (value.IsEmpty)
            {
                return null;
            }

            return value.ToDouble();
        }

        private static bool? ToNullableBool(PropertyValue value)
        {
            if (value == null)
            {
                throw new InvalidOperationException("Свойство отсутствует.");
            }

            if (value.IsEmpty)
            {
                return null;
            }

            return value.ToBool();
        }

        private static PotentialKind MapPotential(Pin.PotentialType value)
        {
            switch (value)
            {
                case Pin.PotentialType.Neutral:
                    return PotentialKind.Neutral;
                case Pin.PotentialType.L:
                    return PotentialKind.L;
                case Pin.PotentialType.N:
                    return PotentialKind.N;
                case Pin.PotentialType.PE:
                    return PotentialKind.PE;
                case Pin.PotentialType.Plus:
                    return PotentialKind.Plus;
                case Pin.PotentialType.M:
                    return PotentialKind.M;
                case Pin.PotentialType.Minus:
                    return PotentialKind.Minus;
                case Pin.PotentialType.SH:
                    return PotentialKind.SH;
                case Pin.PotentialType.PEN:
                    return PotentialKind.PEN;
                default:
                    return PotentialKind.Unknown;
            }
        }
    }
}
