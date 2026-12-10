using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.OpenPosterDB.Providers
{
    /// <summary>
    /// Supplies OpenPosterDB season posters (with season-level rating badges) for TV seasons.
    /// Built from the parent series' external id plus the season number, e.g.
    /// <c>imdb/season-default/season-tt0903747-S1.jpg</c>. Needs an OpenPosterDB version with
    /// season posters; older versions have no <c>season-default</c> endpoint.
    /// </summary>
    public class OpenPosterDbSeasonImageProvider : OpenPosterDbImageProvider
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="OpenPosterDbSeasonImageProvider"/> class.
        /// </summary>
        /// <param name="httpClientFactory">Instance of the <see cref="IHttpClientFactory"/> interface.</param>
        public OpenPosterDbSeasonImageProvider(IHttpClientFactory httpClientFactory)
            : base(httpClientFactory)
        {
        }

        /// <inheritdoc />
        public override bool Supports(BaseItem item) => item is Season;

        /// <inheritdoc />
        public override IEnumerable<ImageType> GetSupportedImages(BaseItem item)
        {
            var config = Plugin.Instance?.Configuration;
            if (config is not null && config.EnableSeasons)
            {
                yield return ImageType.Primary;
            }
        }

        /// <inheritdoc />
        protected override string KindFor(ImageType type) =>
            type == ImageType.Primary ? "season" : base.KindFor(type);

        /// <inheritdoc />
        protected override OpdbId? ResolveId(BaseItem item)
        {
            // Season 0 is "Specials", which OpenPosterDB serves like any other season.
            if (item is not Season season || season.IndexNumber is not int number || number < 0)
            {
                return null;
            }

            var series = season.Series;
            if (series is null)
            {
                return null;
            }

            var id = MovieOrSeriesId(series, isSeries: true);
            if (id is null)
            {
                return null;
            }

            // Season ids take the bare series id: drop the "series-" prefix TMDB ids carry.
            const string SeriesPrefix = "series-";
            var seriesId = id.Value.IdValueBase.StartsWith(SeriesPrefix, System.StringComparison.Ordinal)
                ? id.Value.IdValueBase.Substring(SeriesPrefix.Length)
                : id.Value.IdValueBase;

            return new OpdbId(
                id.Value.IdType,
                string.Format(CultureInfo.InvariantCulture, "season-{0}-S{1}", seriesId, number));
        }
    }
}
