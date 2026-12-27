using Microsoft.AspNetCore.Http;
using Polly;
using Polly.Retry;

namespace CustomerSupportPlateform.Infrastructure.Policies; 


public class OllamaPolicy 
{

    public static AsyncRetryPolicy<HttpResponseMessage> ImmediatRetry =>
        Policy.HandleResult<HttpResponseMessage>(static res =>!res.IsSuccessStatusCode)
              .RetryAsync(7);
    public static AsyncRetryPolicy<HttpResponseMessage> WaitAndTry =>
        Policy.HandleResult<HttpResponseMessage>(static res => !res.IsSuccessStatusCode)
        .WaitAndRetryAsync(8, static n =>TimeSpan.FromSeconds(Math.Pow(2,n)));
}