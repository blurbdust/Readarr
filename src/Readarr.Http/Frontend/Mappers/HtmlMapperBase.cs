using System;
using System.IO;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;

namespace Readarr.Http.Frontend.Mappers
{
    public abstract class HtmlMapperBase : StaticResourceMapperBase
    {
        private readonly IDiskProvider _diskProvider;
        private readonly Lazy<ICacheBreakerProvider> _cacheBreakProviderFactory;

        // Matches asset references with or without attribute quotes: HTML minifiers drop
        // quotes where they are optional, and when that happened this silently stopped
        // matching, which meant no cache breaker was appended and browsers kept serving
        // stale assets after an upgrade. The extension must follow a dot and the reference
        // must end at a delimiter, so that a path like /Content/Images/Icons/x.png is not
        // truncated at the "ico" inside "Icons".
        private static readonly Regex ReplaceRegex = new Regex(@"(?<attribute>href|src)=(?<quote>""?)(?<path>[^\s""'>]*?\.(?<extension>css|js|png|ico|ics|svg|json))\k<quote>(?=[\s>]|$)(?:\s(?<nohash>data-no-hash))?", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private string _generatedContent;

        protected HtmlMapperBase(IDiskProvider diskProvider,
                                 Lazy<ICacheBreakerProvider> cacheBreakProviderFactory,
                                 Logger logger)
            : base(diskProvider, logger)
        {
            _diskProvider = diskProvider;
            _cacheBreakProviderFactory = cacheBreakProviderFactory;
        }

        protected string HtmlPath;
        protected string UrlBase;

        protected override Stream GetContentStream(string filePath)
        {
            var text = GetHtmlText();

            var stream = new MemoryStream();
            var writer = new StreamWriter(stream);
            writer.Write(text);
            writer.Flush();
            stream.Position = 0;
            return stream;
        }

        protected string GetHtmlText()
        {
            if (RuntimeInfo.IsProduction && _generatedContent != null)
            {
                return _generatedContent;
            }

            var text = _diskProvider.ReadAllText(HtmlPath);
            var cacheBreakProvider = _cacheBreakProviderFactory.Value;

            text = ReplaceRegex.Replace(text, match =>
            {
                string url;

                if (match.Groups["nohash"].Success)
                {
                    url = match.Groups["path"].Value;
                }
                else
                {
                    url = cacheBreakProvider.AddCacheBreakerToPath(match.Groups["path"].Value);
                }

                return $"{match.Groups["attribute"].Value}=\"{UrlBase}{url}\"";
            });

            text = text.Replace("__URL_BASE__", UrlBase);

            _generatedContent = text;

            return _generatedContent;
        }
    }
}
