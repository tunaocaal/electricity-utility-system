using Kcetas.Documents.Contracts;
using Kcetas.Documents.Infrastructure.Persistence;
using Kcetas.Documents.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.Documents;

// Documents: photos, field reports, application documents, contract documents. Does not know the owning records (IDocumentOwner).
public static class DocumentsModule
{
    public static IMvcBuilder AddDocumentsModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<DocumentsDbContext>((sp, options) =>
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", DocumentsDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);
        mvc.Services.AddScoped<IDocuments, DocumentStore>();

        return mvc;
    }
}
