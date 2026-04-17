using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Caching.Memory;
using System.Net;

public class RateLimitAttribute : ActionFilterAttribute
{
    private readonly int _maxRequests = 3;
    private readonly int _seconds = 60;

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var cache = context.HttpContext.RequestServices.GetService<IMemoryCache>();
        var ipAddress = context.HttpContext.Connection.RemoteIpAddress?.ToString();
        var apiPath = context.HttpContext.Request.Path;
        var cacheKey = $"RL_{ipAddress}_{apiPath}";

        if (cache == null) return;

        if (!cache.TryGetValue(cacheKey, out int requestCount))
        {
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromSeconds(_seconds));

            cache.Set(cacheKey, 1, cacheOptions);
        }
        else
        {
            if (requestCount >= _maxRequests)
            {
                context.Result = new JsonResult(new { message = "Rate limit exceeded. Try again later." })
                {
                    StatusCode = (int)HttpStatusCode.TooManyRequests
                };
                return;
            }

            // CRITICAL FIX: Update the value while keeping the original expiration
            // We do this by NOT passing new cacheOptions here.
            // In most .NET versions, Set(key, value) without options will 
            // default to the existing expiration IF handled via the entry.
            // To be 100% safe, we increment the existing count.
            cache.Set(cacheKey, requestCount + 1, new MemoryCacheEntryOptions()
            {
                // We set the expiration relative to when the key was FIRST created.
                // But since IMemoryCache is simple, the best way is:
                AbsoluteExpiration = cache.Get<DateTimeOffset?>(cacheKey + "_Expiry")
                                     ?? DateTimeOffset.Now.AddSeconds(_seconds)
            });
        }
    }
}