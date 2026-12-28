namespace Identity.Contracts.Authorization;

/// <summary>
/// Permission codes modules put on their endpoints (spec identity/003). A section is checked with the action of the
/// HTTP method (<c>GET</c> view, <c>DELETE</c> delete, other edit); a special action is checked as it is.
/// </summary>
public static class PermissionCodes
{
    public static class Sections
    {
        public const string Overview = "overview";
        public const string SalesOrders = "sales.orders";
        public const string SalesHistory = "sales.history";
        public const string SalesSiteOrders = "sales.site-orders";
        public const string SalesCustomers = "sales.customers";
        public const string CatalogProducts = "catalog.products";
        public const string CatalogShowcase = "catalog.showcase";
        public const string CatalogCategories = "catalog.categories";
        public const string CatalogPriceTypes = "catalog.price-types";
        public const string CatalogWarehouses = "catalog.warehouses";
        public const string CatalogMedia = "catalog.media";
        public const string SiteHome = "site.home";
        public const string SiteWholesale = "site.wholesale";
        public const string SiteArticles = "site.articles";
        public const string SiteContacts = "site.contacts";
        public const string SiteDocuments = "site.documents";
        public const string SiteGallery = "site.gallery";
        public const string SitePageSeo = "site.page-seo";
        public const string SiteSeoSettings = "site.seo-settings";
        public const string SiteSeoReview = "site.seo-review";
        public const string SiteRedirects = "site.redirects";
        public const string WorkTasks = "work.tasks";
        public const string ReportsSales = "reports.sales";
        public const string SystemRequisites = "system.requisites";
        public const string SystemUsers = "system.users";
        public const string SystemOneCEmployees = "system.one-c-employees";
        public const string SystemRoles = "system.roles";
        public const string SystemWorkReport = "system.work-report";
        public const string SystemBackgroundTasks = "system.background-tasks";
    }

    public static class Specials
    {
        public const string MobileApp = "extra.mobile-app";
        public const string SiteStructure = "extra.site-structure";
        /// <summary>SEO texts, page addresses and search settings; only the role «SEO-адмін» holds it (spec identity/004).</summary>
        public const string Seo = "extra.seo";
        public const string RetailPrices = "extra.retail-prices";
        /// <summary>The purchase price on the product page (spec catalog/017 WS-09).</summary>
        public const string PurchasePrices = "extra.purchase-prices";
    }
}
