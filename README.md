# Readarr

[![Build](../../actions/workflows/build.yml/badge.svg)](../../actions/workflows/build.yml)
[![Metadata health](../../actions/workflows/metadata-health.yml/badge.svg)](../../actions/workflows/metadata-health.yml)
[![License: GPL v3](https://img.shields.io/badge/license-GPLv3-blue.svg)](LICENSE.md)

Readarr is an ebook and audiobook collection manager for Usenet and BitTorrent users. It can monitor multiple RSS feeds for new books from your favorite authors and will grab, sort, and rename them.
Note that only one type of a given book is supported. If you want both an audiobook and ebook of a given book you will need multiple instances.

## Status

This is a maintained fork. The upstream [Readarr project](https://github.com/Readarr/Readarr) was retired in June 2025: its metadata service was shut down, which left the application unable to search for anything at all.

What has changed here:

* **Metadata works again.** The default metadata source now points at a service that is actually running, so a fresh install can search without being configured first. See [Metadata](#metadata) below.
* **Runs on .NET 10 (LTS).** Upstream targeted .NET 6, which went out of support in November 2024.
* **Known vulnerable dependencies removed**, including an unused package that was pulling in a critical advisory.
* **Several latent bugs fixed** that the newer toolchain surfaced, including one that silently broke every write endpoint in the API, and one that broke generated `IN (...)` SQL clauses.
* **Working CI**, replacing the Azure pipeline that pointed at infrastructure this fork does not control.

Upstream's caveat still applies: this is a beta-quality application. Features may be broken or incomplete.

## Metadata

The original metadata service (`api.bookinfo.club`) no longer exists. This fork defaults to the community-run [rreading-glasses](https://github.com/blampe/rreading-glasses) mirror, which implements the same API.

That service is run by a third party and is not affiliated with this project. If you would rather not depend on someone else's server, rreading-glasses can be self-hosted.

To point an instance somewhere else, either:

* set **Settings → Development → Metadata Source**, or
* set the `READARR__METADATASOURCE` environment variable, which takes precedence and is the easier option for containers.

Give the base URL only — for example `https://api.bookinfo.pro`. The service serves from the root, so adding a `/v1` suffix will return an HTML page instead of JSON and lookups will fail.

Because this is the project's single point of failure, a scheduled [metadata health workflow](.github/workflows/metadata-health.yml) exercises it daily so an outage shows up as an outage rather than as a broken pull request.

## Major Features Include

* Can watch for better quality of the ebooks and audiobooks you have and do an automatic upgrade. *e.g. from PDF to AZW3*
* Support for major platforms: Windows, Linux, macOS, Raspberry Pi, etc.
* Automatically detects new books
* Can scan your existing library and download any missing books
* Automatic failed download handling will try another release if one fails
* Manual search so you can pick any release or to see why a release was not downloaded automatically
* Advanced customization for profiles, such that Readarr will always download the copy you want
* Fully configurable book renaming
* SABnzbd, NZBGet, QBittorrent, Deluge, rTorrent, Transmission, uTorrent, and other download clients are supported and integrated
* Full integration with Calibre (add to library, conversion) (Requires Calibre Content Server)
* And a beautiful UI

## Building from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Node.js 22](https://nodejs.org/) with Yarn.

```sh
yarn install --frozen-lockfile
./build.sh --all
```

`build.sh` also takes `--backend`, `--frontend`, `--packages` and `--lint` individually. Set `RID` and `FRAMEWORK` to build for a single runtime, e.g. `RID=linux-x64 FRAMEWORK=net10.0 ./build.sh --backend`.

Tests are split by category, since some of them talk to the network:

```sh
./test.sh Linux Unit Test       # deterministic; what CI runs on every push
./test.sh Linux Network Test    # exercises the live metadata service
```

## Support

This fork is not supported by the Servarr team, and their Discord and wiki cannot help with it. Please raise issues here instead.

The upstream [wiki](https://wiki.servarr.com/readarr) remains a useful reference for general configuration, but anything it says about metadata is out of date.

## Contributors & Developers

This project exists thanks to everyone who contributed to Readarr before it was retired, and to the Sonarr, Radarr and Lidarr projects it descends from.

- [Contribute (GitHub)](CONTRIBUTING.md)

### License

* [GNU GPL v3](http://www.gnu.org/licenses/gpl.html)
* Copyright 2010-2026
