using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Logging;
using Soenneker.Blob.Container.Abstract;
using Soenneker.Blob.Fetch.Abstract;
using Soenneker.Extensions.ValueTask;

namespace Soenneker.Blob.Fetch;

/// <inheritdoc cref="IBlobFetchUtil"/>
public sealed class BlobFetchUtil : IBlobFetchUtil
{
    private static readonly Action<ILogger, string, string?, Exception?> _logListing =
        LoggerMessage.Define<string, string?>(LogLevel.Debug, default, "Getting all blob items from container ({container}) with prefix ({prefix})...", new LogDefineOptions { SkipEnabledCheck = true });

    private static readonly Action<ILogger, string, string?, Exception?> _logListed =
        LoggerMessage.Define<string, string?>(LogLevel.Debug, default, "Completed getting all blob items in container ({container}) with prefix ({prefix})", new LogDefineOptions { SkipEnabledCheck = true });

    private readonly ILogger<BlobFetchUtil> _logger;
    private readonly IBlobContainerUtil _blobContainerUtil;

    public BlobFetchUtil(ILogger<BlobFetchUtil> logger, IBlobContainerUtil blobContainerUtil)
    {
        _logger = logger;
        _blobContainerUtil = blobContainerUtil;
    }

    public async ValueTask<List<BlobItem>> GetAllBlobItems(string blobContainer, string? prefix = null, CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
            _logListing(_logger, blobContainer, prefix, null);

        BlobContainerClient container = await _blobContainerUtil.Get(blobContainer, cancellationToken: cancellationToken)
                                                                .NoSync();

        List<BlobItem>? blobItems = null;

        var blobGetOptions = new GetBlobsOptions
        {
            Prefix = prefix
        };

        AsyncPageable<BlobItem> blobs = container.GetBlobsAsync(blobGetOptions, cancellationToken: cancellationToken);
        await foreach (Page<BlobItem> page in blobs.AsPages().ConfigureAwait(false))
        {
            IReadOnlyList<BlobItem> values = page.Values;
            blobItems ??= new List<BlobItem>(values.Count);
            blobItems.AddRange(values);
        }

        if (_logger.IsEnabled(LogLevel.Debug))
            _logListed(_logger, blobContainer, prefix, null);

        return blobItems ?? [];
    }
}