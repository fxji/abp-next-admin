using LINGYUN.MicroService.Internal.ApiGateway;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Ocelot.Middleware;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Volo.Abp.Http;
using LINGYUN.Abp.Wrapper;

namespace Ocelot.Multiplexer
{
    public class AbpResponseMergeAggregator : IDefinedAggregator
    {
        public ILogger<AbpResponseMergeAggregator> Logger { protected get; set; }
        protected InternalApiGatewayOptions Options { get; }

        public AbpResponseMergeAggregator(
            IOptions<InternalApiGatewayOptions> options)
        {
            Options = options.Value;

            Logger = NullLogger<AbpResponseMergeAggregator>.Instance;
        }

        public async Task<DownstreamResponse> Aggregate(List<HttpContext> responses)
        {
            return await MapAbpApiDefinitionAggregateContentAsync(responses);
        }

        protected virtual async Task<DownstreamResponse> MapAbpApiDefinitionAggregateContentAsync(List<HttpContext> responses)
        {
            JObject responseObject = null;
            JsonMergeSettings mergeSetting = new JsonMergeSettings
            {
                MergeArrayHandling = MergeArrayHandling.Union,
                PropertyNameComparison = System.StringComparison.CurrentCultureIgnoreCase
            };
            // 收集 ABP 标准头
            var headers = new List<KeyValuePair<string, IEnumerable<string>>>();


            foreach (var httpResponse in responses)
            {
                var errorItems = httpResponse.Items.Errors();
                var response = httpResponse.Items.DownstreamResponse();

                // Add response.headers to headers, removing duplicate keys
                foreach (var header in response.Headers)
                {
                    if (!headers.Any(h => h.Key.Equals(header.Key, System.StringComparison.CurrentCultureIgnoreCase)))
                    {
                        headers.Add(new KeyValuePair<string, IEnumerable<string>>(header.Key, header.Values));
                    }
                }

                if (errorItems.Any())
                {
                    // If there are errors, check if we should ignore it
                    if (!Options.AggregationIgnoreError)
                    {
                        // If not, return the first error
                        var errorItem = errorItems.First();
                        string error = errorItems.Select(x => x.Message).JoinAsString(";");
                        if (httpResponse.Response.Headers.ContainsKey(AbpHttpConsts.AbpErrorFormat))
                        {
                            // If the error is in abp error format, read the error content
                            error = await response.Content.ReadAsStringAsync();
                        }

                        // Create a new DownstreamResponse with the error content
                        var errorContent = new StringContent(error)
                        {
                            Headers = { ContentType = new MediaTypeHeaderValue("application/json") }
                        };
                        if (httpResponse.Response.Headers.ContainsKey(AbpHttpConsts.AbpErrorFormat))
                        {
                            // Add the abp error format header
                            errorContent.Headers.Add(AbpHttpConsts.AbpErrorFormat, "true");
                        }

                        // Return the error response
                        return new DownstreamResponse(
                            errorContent,
                            (HttpStatusCode)errorItem.HttpStatusCode,
                            httpResponse.Response.Headers.Select(x => new Header(x.Key, x.Value)).ToList(),
                            errorItem.Message);
                    }
                    else
                    {
                        // If we should ignore the error, log a warning
                        var route = httpResponse.Items.DownstreamRoute();
                        var service = route.ServiceName ?? route.LoadBalancerKey ?? route.DownstreamPathTemplate.Value;
                        Logger.LogWarning($"The downstream service {service} returned an error, which is configured to be ignored");
                        continue;
                    }
                }


                // If there are no errors, read the content of the response
                var content = await response.Content.ReadAsStringAsync();

                try
                {
                    // Deserialize the content into a json object
                    var contentObject = JsonConvert.DeserializeObject(content);
                    if (responseObject == null)
                    {
                        // If this is the first response, set the response object to the content
                        responseObject = JObject.FromObject(contentObject);
                    }
                    else
                    {
                        // If this is not the first response, merge the content into the response object
                        responseObject.Merge(contentObject, mergeSetting);
                    }
                }
                catch (System.Exception ex)
                {
                    // If there is an exception, log an error
                    Logger.LogError(ex, "An error occurred in the aggregate route request result.");
                    // Return an error response
                    return new DownstreamResponse(
                        null,
                        HttpStatusCode.InternalServerError,
                        new List<KeyValuePair<string, IEnumerable<string>>>(),
                        content);
                }
            }

            // If there are no responses, return a 404 response
            if (responseObject == null)
            {
                return new DownstreamResponse(
                    null,
                    HttpStatusCode.NotFound,
                    new List<KeyValuePair<string, IEnumerable<string>>>(),
                    "Not Found");
            }

            // Create a new StringContent with the response object
            // var stringContent = new StringContent(responseObject.ToString())
            // {
            //     Headers = { ContentType = new MediaTypeHeaderValue("application/json") }
            // };





            // 创建最终响应内容
            var stringContent = new StringContent(responseObject.ToString())
            {
                Headers = { ContentType = new MediaTypeHeaderValue("application/json") }
            };

            // 返回聚合响应（保留 header）
            return new DownstreamResponse(
                stringContent,
                HttpStatusCode.OK,
                headers,
                "OK");


            // Return the response
            // return new DownstreamResponse(
            //     stringContent,
            //     HttpStatusCode.OK,
            //     new List<KeyValuePair<string, IEnumerable<string>>>(),
            //     "OK");
        }

    }
}
