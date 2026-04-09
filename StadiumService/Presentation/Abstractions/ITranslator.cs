namespace StadiumService.Presentation.Abstractions;

/// <summary>
/// One-way, in-memory transformation from a source model to a target model.
/// Used to convert persistence models to gRPC response messages on the read path.
/// </summary>
public interface ITranslator<in TSource, out TTarget>
{
    TTarget Translate(TSource source);
}
