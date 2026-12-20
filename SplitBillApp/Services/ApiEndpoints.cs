namespace SplitBillApp.Services;

public static class ApiEndpoints
{
#if RELEASE
    public const string BaseUrl = "https://splitbillapp-tn1d.onrender.com";
#else
    public static string BaseUrl => OperatingSystem.IsAndroid()
        ? "http://10.0.2.2:5088"
        : "http://localhost:5088";
#endif

    public static Uri BaseUri => new(BaseUrl.EndsWith('/') ? BaseUrl : BaseUrl + "/");
}


