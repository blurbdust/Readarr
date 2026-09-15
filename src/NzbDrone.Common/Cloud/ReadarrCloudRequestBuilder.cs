using NzbDrone.Common.Http;

namespace NzbDrone.Common.Cloud
{
    public interface IReadarrCloudRequestBuilder
    {
        IHttpRequestBuilderFactory Services { get; }
        IHttpRequestBuilderFactory Metadata { get; }
    }

    public class ReadarrCloudRequestBuilder : IReadarrCloudRequestBuilder
    {
        public ReadarrCloudRequestBuilder()
        {
            //TODO: Create Update Endpoint
            Services = new HttpRequestBuilder("https://readarr.servarr.com/v1/")
                .CreateFactory();

            // The original Servarr metadata service (api.bookinfo.club) was shut down when
            // the project was retired and no longer resolves, which left a fresh install
            // unable to search for anything at all. Default to the community-run
            // rreading-glasses mirror, which implements the same API, and note that it
            // serves from the root rather than under a /v1 prefix.
            // Override per-instance in Settings -> Development, or with READARR__METADATASOURCE.
            Metadata = new HttpRequestBuilder("https://api.bookinfo.pro/{route}")
                .CreateFactory();
        }

        public IHttpRequestBuilderFactory Services { get; }

        public IHttpRequestBuilderFactory Metadata { get; }
    }
}
