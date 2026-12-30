namespace Cohesio.Offerings.Domain;

/// <summary>Stable Academy-scoped permission codes owned by the Course Offerings module.</summary>
public static class OfferingsPermissionCatalog
{
    public const string OfferingsRead = "offerings.offerings.read";
    public const string OfferingsManage = "offerings.offerings.manage";
    public const string OfferingsPublish = "offerings.offerings.publish";
    public const string AvailabilityApprove = "offerings.availability.approve";
    public const string CohortsManage = "offerings.cohorts.manage";
}
