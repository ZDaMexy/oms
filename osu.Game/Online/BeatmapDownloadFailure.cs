// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.IO;
using System.Net;
using System.Net.Http;

namespace osu.Game.Online
{
    public enum BeatmapDownloadFailure
    {
        None,
        Timeout,
        TooLarge,
        Incomplete,
        Source,
        MissingPackage,
        Transfer,
        Access,
        InvalidPackage,
        ImportStorage,
    }

    internal sealed class PackageSizeLimitException : IOException
    {
        public PackageSizeLimitException()
            : base("The package exceeds the download size limit.")
        {
        }
    }

    internal static class BeatmapDownloadFailures
    {
        public static BeatmapDownloadFailure For(Exception error, bool importing) => error switch
        {
            PackageSizeLimitException => BeatmapDownloadFailure.TooLarge,
            UnauthorizedAccessException => BeatmapDownloadFailure.Access,
            EndOfStreamException when !importing => BeatmapDownloadFailure.Incomplete,
            HttpRequestException { StatusCode: HttpStatusCode.NotFound or HttpStatusCode.Gone } => BeatmapDownloadFailure.MissingPackage,
            HttpRequestException => BeatmapDownloadFailure.Source,
            InvalidDataException when importing => BeatmapDownloadFailure.InvalidPackage,
            InvalidDataException => BeatmapDownloadFailure.Source,
            IOException when importing => BeatmapDownloadFailure.ImportStorage,
            IOException => BeatmapDownloadFailure.Transfer,
            _ => throw new ArgumentOutOfRangeException(nameof(error)),
        };
    }
}
