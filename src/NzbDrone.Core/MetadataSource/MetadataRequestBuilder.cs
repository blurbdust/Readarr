using System;
using NzbDrone.Common.Cloud;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Core.MetadataSource
{
    public interface IMetadataRequestBuilder
    {
        IHttpRequestBuilderFactory GetRequestBuilder();
    }

    public class MetadataRequestBuilder : IMetadataRequestBuilder
    {
        public const string MetadataSourceEnvironmentVariable = "READARR__METADATASOURCE";

        private readonly IConfigService _configService;

        private readonly IReadarrCloudRequestBuilder _defaultRequestFactory;

        public MetadataRequestBuilder(IConfigService configService, IReadarrCloudRequestBuilder defaultRequestBuilder)
        {
            _configService = configService;
            _defaultRequestFactory = defaultRequestBuilder;
        }

        public IHttpRequestBuilderFactory GetRequestBuilder()
        {
            // Environment first, then the stored setting, then the built-in default. The
            // override matters for containers: if the configured source is unreachable the
            // UI is hard to use, so there has to be a way in that does not require the UI.
            var source = Environment.GetEnvironmentVariable(MetadataSourceEnvironmentVariable);

            if (source.IsNullOrWhiteSpace())
            {
                source = _configService.MetadataSource;
            }

            if (source.IsNotNullOrWhiteSpace())
            {
                return new HttpRequestBuilder(source.TrimEnd("/") + "/{route}").KeepAlive().CreateFactory();
            }

            return _defaultRequestFactory.Metadata;
        }
    }
}
