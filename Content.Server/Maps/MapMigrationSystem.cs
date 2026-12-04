using System.Collections.Generic; // inky edit
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using Robust.Shared.ContentPack;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map.Events;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.Markdown;
using Robust.Shared.Serialization.Markdown.Mapping;
using Robust.Shared.Serialization.Markdown.Value;
using Robust.Shared.Utility;

namespace Content.Server.Maps;

/// <summary>
///     Performs basic map migration operations by listening for engine <see cref="MapLoaderSystem"/> events.
/// </summary>
public sealed partial class MapMigrationSystem : EntitySystem
{
    [Dependency] private IResourceManager _resMan = default!;

    private readonly List<string> MigrationFiles = ["/migration.yml", "/migrationInky.yml"]; // inky edit

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<BeforeEntityReadEvent>(OnBeforeReadEvent);

#if DEBUG
        // inky edit
        var migrations = new BeforeEntityReadEvent();
        OnBeforeReadEvent(migrations);

        foreach (var newId in migrations.RenamedPrototypes.Values)
            DebugTools.Assert(ProtoMan.HasIndex<EntityPrototype>(newId), $"{newId} is not an entity prototype.");
        // /inky edit
#endif
    }

    private bool TryReadFile(string migrationFile, [NotNullWhen(true)] out MappingDataNode? mappings) // inky edit
    {
        mappings = null;
        var path = new ResPath(migrationFile); // inky edit
        if (!_resMan.TryContentFileRead(path, out var stream))
            return false;

        using var reader = new StreamReader(stream, EncodingHelpers.UTF8);
        var documents = DataNodeParser.ParseYamlStream(reader).FirstOrDefault();

        if (documents == null)
            return false;

        mappings = (MappingDataNode) documents.Root;
        return true;
    }

    private void OnBeforeReadEvent(BeforeEntityReadEvent ev)
    {
        // inky edit
        foreach (var migrationFile in MigrationFiles)
        {
            if (!TryReadFile(migrationFile, out var mappings))
                continue;

            foreach (var (key, value) in mappings)
            {
                if (value is not ValueDataNode valueNode)
                    continue;

                if (string.IsNullOrWhiteSpace(valueNode.Value) || valueNode.Value == "null")
                {
                    ev.RenamedPrototypes.Remove(key);
                    ev.DeletedPrototypes.Add(key);
                    continue;
                }

                ev.DeletedPrototypes.Remove(key);
                if (valueNode.Value == key)
                    ev.RenamedPrototypes.Remove(key);
                else
                    ev.RenamedPrototypes[key] = valueNode.Value;
            }
        }
        // /inky edit
    }
}
