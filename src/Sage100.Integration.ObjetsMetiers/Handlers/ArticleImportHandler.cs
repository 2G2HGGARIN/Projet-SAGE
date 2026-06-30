using Sage100.Integration.Contracts;
using Sage100.Integration.ObjetsMetiers.Com;

namespace Sage100.Integration.ObjetsMetiers.Handlers;

/// <summary>
/// Import des fiches articles (base commerciale, <c>IBOArticle3</c> via
/// <c>FactoryArticle</c>). Clé d'identité : <c>AR_Ref</c>.
/// </summary>
public sealed class ArticleImportHandler : FlatImportHandler
{
    public override SageDomain Domain => SageDomain.Article;
    protected override string FactoryProperty => "FactoryArticle";
    protected override string KeyProperty => "AR_Ref";
    protected override string ExistMethod => "ExistReference";
    protected override string ReadMethod => "ReadReference";

    protected override object? ResolveApplication(SageSession session) => session.Commerciale;
}
