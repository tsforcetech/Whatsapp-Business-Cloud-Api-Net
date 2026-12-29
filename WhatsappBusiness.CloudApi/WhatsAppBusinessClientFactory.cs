using System;
using System.Net.Http;
using WhatsappBusiness.CloudApi.Configurations;
using WhatsappBusiness.CloudApi.Interfaces;

namespace WhatsappBusiness.CloudApi
{
	public class WhatsAppBusinessClientFactory : IWhatsAppBusinessClientFactory
	{
		private readonly IHttpClientFactory _httpClientFactory;

		public WhatsAppBusinessClientFactory(IHttpClientFactory httpClientFactory)
		{
			_httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
		}

		public IWhatsAppBusinessClient Create(WhatsAppBusinessCloudApiConfig config)
		{
			return new WhatsAppBusinessClient(config, _httpClientFactory);
		}
	}
}
