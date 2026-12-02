using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace LocalRag.Configuration;

/// <summary>Preserves schema-v1 <c>LocalRag:Weaviate</c> configuration during the schema-v2 transition.</summary>
public sealed class LocalRagOptionsCompatibilityPostConfigure(IConfiguration configuration) : IPostConfigureOptions<LocalRagOptions>
{
    public void PostConfigure(string? name, LocalRagOptions options)
    {
        var vectorStore = configuration.GetSection($"{LocalRagOptions.SectionName}:VectorStore");
        var hasCurrentWeaviate = vectorStore.GetSection(nameof(VectorStoreOptions.Weaviate)).Exists();
        var hasLegacyWeaviate = configuration.GetSection($"{LocalRagOptions.SectionName}:Weaviate").Exists();
        if (hasLegacyWeaviate || hasCurrentWeaviate)
        {
            options.VectorStore = new VectorStoreOptions
            {
                Provider = vectorStore[nameof(VectorStoreOptions.Provider)] is null
                    ? VectorStoreProvider.Weaviate
                    : options.VectorStore.Provider,
                Weaviate = hasCurrentWeaviate ? options.VectorStore.Weaviate : options.Weaviate,
                LanceDb = options.VectorStore.LanceDb
            };
        }
    }
}
