using Microsoft.Extensions.Logging;

using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;

namespace Ai12z.Umbraco.Widgets.Provisioning;

/// <summary>
/// Creates widget element types in the customer's Umbraco install if they
/// don't already exist. Idempotent — safe to call on every boot. Never
/// mutates an existing element type, even if the in-code definition has
/// drifted from what's in the customer's DB. Schema migrations between
/// package versions ship as new aliases (see UMBRACO-WIDGETS.md, decision 1).
/// </summary>
public class WidgetElementTypeProvisioner
{
    private readonly IContentTypeService _contentTypeService;
    private readonly IDataTypeService _dataTypeService;
    private readonly IShortStringHelper _shortStringHelper;
    private readonly IWidgetElementTypeRegistry _registry;
    private readonly ILogger<WidgetElementTypeProvisioner> _logger;

    // Single property group per element type — keeps the block edit modal
    // tidy. If a future widget needs grouped fields, this becomes
    // per-definition.
    private const string DefaultGroupName = "Settings";
    private const string DefaultGroupAlias = "settings";

    public WidgetElementTypeProvisioner(
        IContentTypeService contentTypeService,
        IDataTypeService dataTypeService,
        IShortStringHelper shortStringHelper,
        IWidgetElementTypeRegistry registry,
        ILogger<WidgetElementTypeProvisioner> logger)
    {
        _contentTypeService = contentTypeService;
        _dataTypeService = dataTypeService;
        _shortStringHelper = shortStringHelper;
        _registry = registry;
        _logger = logger;
    }

    public void Provision()
    {
        var definitions = _registry.Definitions;
        if (definitions.Count == 0)
        {
            _logger.LogInformation(
                "ai12z widgets: no element-type definitions registered, nothing to provision.");
            return;
        }

        var created = 0;
        var skipped = 0;

        foreach (var definition in definitions)
        {
            if (_contentTypeService.Get(definition.Alias) is not null)
            {
                _logger.LogDebug(
                    "ai12z widgets: element type '{Alias}' already exists, leaving untouched.",
                    definition.Alias);
                skipped++;
                continue;
            }

            try
            {
                CreateElementType(definition);
                _logger.LogInformation(
                    "ai12z widgets: created element type '{Alias}' ({Name}).",
                    definition.Alias, definition.Name);
                created++;
            }
            catch (Exception ex)
            {
                // Never throw out of provisioning — a single bad definition
                // shouldn't take down the whole site. Log loudly so a
                // missing widget is visible without the site being down.
                _logger.LogError(ex,
                    "ai12z widgets: failed to create element type '{Alias}'.",
                    definition.Alias);
            }
        }

        _logger.LogInformation(
            "ai12z widgets: provisioning complete. {Created} created, {Skipped} already existed.",
            created, skipped);
    }

    private void CreateElementType(WidgetElementTypeDefinition definition)
    {
        var elementType = new ContentType(_shortStringHelper, parentId: -1)
        {
            Alias = definition.Alias,
            Name = definition.Name,
            Description = definition.Description,
            Icon = definition.Icon,
            IsElement = true,
        };

        elementType.PropertyGroups.Add(new PropertyGroup(false)
        {
            Name = DefaultGroupName,
            Alias = DefaultGroupAlias,
            SortOrder = 1,
        });

        foreach (var prop in definition.Properties)
        {
            var dataType = ResolveDataType(prop.PropertyEditorAlias)
                ?? throw new InvalidOperationException(
                    $"No Data Type registered for editor alias '{prop.PropertyEditorAlias}'.");

            var propertyType = new PropertyType(_shortStringHelper, dataType)
            {
                Alias = prop.Alias,
                Name = prop.Name,
                Description = prop.Description,
                Mandatory = prop.Mandatory,
                SortOrder = prop.SortOrder,
            };

            elementType.AddPropertyType(propertyType, DefaultGroupAlias);
        }

        _contentTypeService.Save(elementType);
    }

    // Picks the first Data Type registered against the editor alias —
    // matches Umbraco's built-in defaults (e.g. the stock "Textstring" Data
    // Type for Umbraco.TextBox). If a customer ships their own preferred
    // Data Type for the same editor and that's the only one, we'll use
    // theirs; that's intentional, since they presumably want consistent
    // editor configuration across the site.
    private IDataType? ResolveDataType(string editorAlias) =>
        _dataTypeService.GetByEditorAlias(editorAlias).FirstOrDefault();
}
