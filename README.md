# Jellyfin Plugin — OpenPosterDB

A Jellyfin remote image provider for [OpenPosterDB](https://github.com/PNRxA/openposterdb). It fetches
posters, backdrops, logos, season posters and episode stills — with rating badges overlaid — from your OpenPosterDB
instance and offers them as artwork for items in your library.

The instance Base URL and API key are configurable, so the plugin points at whichever OpenPosterDB
instance you run.

For each library item, it asks Jellyfin to fetch artwork from:

```
{BaseUrl}/{ApiKey}/{id_type}/{poster|backdrop|logo|season|episode}-default/{id_value}.{jpg|png}
```

…resolving `id_type`/`id_value` from the item's IMDb / TMDB / TVDB ids.

## Features

- **Movies** — poster (Primary), backdrop, logo
- **Series** — poster (Primary), backdrop, logo
- **Seasons** — season poster (Primary) with season-level rating badges. Needs an OpenPosterDB
  version with season posters; older versions have no `season-default` endpoint, so turn the
  **Season posters** toggle off there.
- **Episodes** — per-episode still with episode-level rating badges
- Configurable **Base URL** + **API key**, validated against `/{ApiKey}/isValid`
- Per-image-type toggles
- Optional **extra query** passthrough for OpenPosterDB styling params
  (`lang`, `imageSize`, `badge_size`, `ratings_limit`, …)

## Install (plugin repository)

1. In Jellyfin: **Dashboard → Plugins → Repositories → +**
2. Add this repository manifest URL:
   ```
   https://raw.githubusercontent.com/PNRxA/jellyfin-plugin-openposterdb/main/manifest.json
   ```
3. **Dashboard → Plugins → Catalog → OpenPosterDB → Install**, then restart Jellyfin.
4. **Dashboard → Plugins → OpenPosterDB** and set:
   - **Base URL** — e.g. `https://openposterdb.com` or `http://your-host:3000`
   - **API key** — your 64-character OpenPosterDB key
   - **Image-type toggles** — enable/disable posters, backdrops, logos, season posters and episode stills
   - **Extra query parameters** *(optional)* — appended to every request, e.g.
     `lang=de&imageSize=large&badge_size=l` (see the OpenPosterDB docs for the full list)
   - Click **Test connection** — it loads a sample poster to confirm the Base URL and key work.
5. For each **Movies** / **Shows** library: **Manage Library → Edit → Image Fetchers**, drag
   **OpenPosterDB** to the top so it wins.
6. To backfill existing items: **Scan Library** with **“Replace existing images”** enabled.

> Jellyfin downloads the chosen image **server-side**, so your OpenPosterDB instance only needs to be
> reachable from the Jellyfin server (the “Test connection” button, however, runs in your browser).

## How IDs are mapped

| Item | Preferred id | Example OpenPosterDB path |
|------|--------------|---------------------------|
| Movie | IMDb → TMDB → TVDB | `/imdb/poster-default/tt0111161.jpg`, `/tmdb/poster-default/movie-550.jpg` |
| Series | IMDb → TMDB → TVDB | `/tmdb/poster-default/series-1396.jpg` |
| Season | parent series id + season number | `/imdb/season-default/season-tt0903747-S1.jpg`, `/tmdb/season-default/season-1396-S1.jpg` |
| Episode | parent series id + S/E | `/imdb/episode-default/episode-tt0903747-S1E1.jpg` |

IMDb is preferred because it is the most reliably populated id and OpenPosterDB cross-resolves it via
TMDB. Logos are requested as `.png`; everything else as `.jpg`.

## Build from source

Requires the .NET 10 SDK (the published build targets Jellyfin 12.0 / `net10.0`; the legacy
Jellyfin 10.11 / `net9.0` and 10.10 / `net8.0` builds need the .NET 9 and .NET 8 SDKs respectively).

```bash
dotnet build --configuration Release
# -> Jellyfin.Plugin.OpenPosterDB/bin/Release/net10.0/Jellyfin.Plugin.OpenPosterDB.dll
```

To produce an installable plugin zip (matching the manifest), use
[`jprm`](https://github.com/oddstr13/jellyfin-plugin-repository-manager):

```bash
pip install jprm
jprm plugin build .
```

### Releasing

1. Bump `AssemblyVersion` / `FileVersion` in the `.csproj` and `version` + `changelog` in
   `build.yaml` (four-part version, e.g. `1.2.0.0`), and merge to `main`.
2. `git tag v1.2.0.0 && git push origin v1.2.0.0` triggers `.github/workflows/release.yml`, which
   builds the zip, attaches it to a GitHub Release, and then runs `scripts/publish-manifest.py` to
   add the version to `manifest.json` on `main` (asset URL, MD5 checksum, timestamp, and the
   newest `build.yaml` changelog section) in a `release: publish vX.Y.Z.W to plugin manifest` commit.

No manual `manifest.json` edit is needed. If a release ever has to be republished, re-running the
script with the zip and its asset URL replaces that version's entry.

## Jellyfin version / ABI

Targets **Jellyfin 12.0.x** (net10.0, `Jellyfin.Controller` 12.0.0, `targetAbi` 12.0.0.0).

The published `manifest.json` also keeps a **10.11.x** build (`1.1.0.1`, net9.0, `targetAbi`
10.11.0.0) and a **10.10.x** build (`1.0.0.1`, net8.0, `targetAbi` 10.10.3.0); Jellyfin
automatically installs the newest version whose `targetAbi` your server satisfies, so 10.10.3+ servers
get `1.0.0.1`, 10.11 servers get `1.1.0.1` and 12.0 servers get `1.2.0.0` (once it is published).

The manifest entry for a new version is added by the release commit, after the tagged release and its
zip exist, so `main` never advertises a download that is not there yet.

To re-target another Jellyfin line: set `<TargetFramework>` (net10.0 for 12.0, net9.0 for 10.11,
net8.0 for 10.10) and the `Jellyfin.Controller` version in the `.csproj`, and update `targetAbi` /
`framework` in `build.yaml` and `manifest.json` to match.

## Troubleshooting

- **No OpenPosterDB images appear** — raise OpenPosterDB in the library's *Image Fetchers* order and
  re-scan with *Replace existing images*. Jellyfin auto-applies the first enabled fetcher for
  single-value image types (Primary/Logo).
- **“Test connection” fails but the key is valid** — the test runs in your *browser*; make sure the
  Base URL is reachable from where you opened the dashboard. The actual image fetch happens on the
  *server* and only needs server→instance reachability.
- **Episode stills missing** — OpenPosterDB needs the series id + season/episode numbers; items with
  no season/episode metadata are skipped. IMDb episode ratings additionally require an OMDb key on the
  OpenPosterDB side.
- **Season posters missing** — check that your OpenPosterDB version has season posters, and that the
  season has a season number. Seasons without their own artwork get the series poster with that
  season's ratings.

## License

[MIT](LICENSE) — not affiliated with the Jellyfin project.
