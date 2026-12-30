namespace Cohesio.Catalog.Domain;

/// <summary>Content block modality within a <see cref="CurriculumLesson"/>.</summary>
public enum ContentBlockType
{
    RichText = 0,
    Video = 1,
    Document = 2,
    ExternalLink = 3,
    DownloadableAsset = 4
}
