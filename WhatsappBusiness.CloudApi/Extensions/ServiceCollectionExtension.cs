using Microsoft.Extensions.DependencyInjection;
#if !NET472
using Polly;
using Polly.Extensions.Http;
#endif
using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using WhatsappBusiness.CloudApi.Configurations;
using WhatsappBusiness.CloudApi.Interfaces;

namespace WhatsappBusiness.CloudApi.Extensions
{
    public static class ServiceCollectionExtension
    {
        /// <summary>
        /// Creating a whatsapp business cloud api service collection to be used in projects that support dependency injection.
        /// </summary>
        /// <param name="services"></param>
        /// <param name="whatsAppBusinessPhoneNumberId"></param>
        public static void AddWhatsAppBusinessCloudApiService(this IServiceCollection services, WhatsAppBusinessCloudApiConfig whatsAppConfig, string? graphAPIVersion = null)
        {
            RegisterCoreServices(services, whatsAppConfig);

            var baseAddress = ResolveBaseAddress(graphAPIVersion);

            services.AddHttpClient("WhatsAppBusinessApiClient", client =>
            {
                client.BaseAddress = baseAddress;
                client.Timeout = TimeSpan.FromMinutes(10);
            }).ConfigurePrimaryHttpMessageHandler(() => CreatePrimaryHttpHandler())
#if !NET472
              .AddPolicyHandler(SelectRetryPolicy);
#else
              ;
#endif

            services.AddHttpClient<IWhatsAppBusinessClient, WhatsAppBusinessClient>(options =>
            {
                options.BaseAddress = baseAddress;
                options.Timeout = TimeSpan.FromMinutes(10);
            }).ConfigurePrimaryHttpMessageHandler(() => CreatePrimaryHttpHandler())
#if !NET472
              .AddPolicyHandler(SelectRetryPolicy);
#else
              ;
#endif
        }

        public static void AddWhatsAppBusinessCloudApiService<THandler>(this IServiceCollection services, WhatsAppBusinessCloudApiConfig whatsAppConfig, string? graphAPIVersion = null) where THandler : HttpMessageHandler
        {
            RegisterCoreServices(services, whatsAppConfig);

            var baseAddress = ResolveBaseAddress(graphAPIVersion);

            services.AddHttpClient("WhatsAppBusinessApiClient", options =>
            {
                options.BaseAddress = baseAddress;
                options.Timeout = TimeSpan.FromMinutes(10);
            }).SetHandlerLifetime(Timeout.InfiniteTimeSpan)
              .ConfigurePrimaryHttpMessageHandler<THandler>()
#if !NET472
              .AddPolicyHandler(SelectRetryPolicy);
#else
              ;
#endif

            services.AddHttpClient<IWhatsAppBusinessClient, WhatsAppBusinessClient>(options =>
            {
                options.BaseAddress = baseAddress;
                options.Timeout = TimeSpan.FromMinutes(10);
            }).SetHandlerLifetime(Timeout.InfiniteTimeSpan)
              .ConfigurePrimaryHttpMessageHandler<THandler>()
#if !NET472
              .AddPolicyHandler(SelectRetryPolicy);
#else
              ;
#endif
        }

        private static void RegisterCoreServices(IServiceCollection services, WhatsAppBusinessCloudApiConfig whatsAppConfig)
        {
            services.AddTransient<IWhatsAppBusinessClientFactory, WhatsAppBusinessClientFactory>();

            services.AddSingleton(new WhatsAppBusinessCloudApiConfig
            {
                WhatsAppBusinessPhoneNumberId = whatsAppConfig.WhatsAppBusinessPhoneNumberId,
                WhatsAppBusinessAccountId = whatsAppConfig.WhatsAppBusinessAccountId,
                WhatsAppBusinessId = whatsAppConfig.WhatsAppBusinessId,
                GroupId = whatsAppConfig.GroupId,
                AccessToken = whatsAppConfig.AccessToken,
                AppName = whatsAppConfig.AppName,
                Version = whatsAppConfig.Version,
                WebhookVerifyToken = whatsAppConfig.WebhookVerifyToken
            });
        }

        private static Uri ResolveBaseAddress(string? graphAPIVersion)
        {
            return (string.IsNullOrWhiteSpace(graphAPIVersion))
                ? WhatsAppBusinessRequestEndpoint.BaseAddress
                : new Uri(WhatsAppBusinessRequestEndpoint.GraphApiVersionBaseAddress.ToString().Replace("{{api-version}}", graphAPIVersion));
        }

        private static HttpClientHandler CreatePrimaryHttpHandler()
        {
            var handler = new HttpClientHandler
            {
                // Shared pooled handlers must never persist or leak cookies across tenants.
                UseCookies = false
            };

            if (handler.SupportsAutomaticDecompression)
            {
                handler.AutomaticDecompression = DecompressionMethods.Deflate | DecompressionMethods.GZip;
            }

            return handler;
        }

#if !NET472
        private static readonly IAsyncPolicy<HttpResponseMessage> _getRetryPolicy =
            HttpPolicyExtensions.HandleTransientHttpError()
                .WaitAndRetryAsync(1, retryAttempt =>
                {
#if NET6_0_OR_GREATER
                    return TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)) + TimeSpan.FromMilliseconds(Random.Shared.Next(0, 100));
#else
                    return TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)) + TimeSpan.FromMilliseconds(new Random().Next(0, 100));
#endif
                });

        private static readonly IAsyncPolicy<HttpResponseMessage> _noOpPolicy =
            Policy.NoOpAsync().AsAsyncPolicy<HttpResponseMessage>();

        private static IAsyncPolicy<HttpResponseMessage> SelectRetryPolicy(HttpRequestMessage request)
        {
            return request.Method.Equals(HttpMethod.Get) ? _getRetryPolicy : _noOpPolicy;
        }
#endif
    }
}
