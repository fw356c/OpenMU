// <copyright file="AvatarImage.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Operations.Avatars;

using System.IO;
using System.Threading;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Memory;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

/// <summary>
/// Turns an uploaded picture into the stored avatar of a character: a square PNG of <see cref="Size"/> pixels.
/// </summary>
/// <remarks>
/// Only PNG, JPEG and WebP are decoded; anything else is refused, also when it is a valid picture of another format.
/// The picture is cropped to a square, by the given rectangle or else around its centre, resized and encoded again as
/// PNG without any metadata (no EXIF, no location, no comments), so that nothing of the uploaded file but its pixels
/// is ever served. Pictures are decoded one at a time and their size is checked before decoding, so that a small file
/// which unpacks to a huge picture can't use up the memory of the server.
/// </remarks>
public static class AvatarImage
{
    /// <summary>
    /// The width and height of an avatar in pixels.
    /// </summary>
    /// <remarks>It's fixed, because the game client and the website expect avatars of exactly this size.</remarks>
    public const int Size = 128;

    /// <summary>
    /// The maximum size of an uploaded file in bytes (2 MiB).
    /// </summary>
    public const int MaximumUploadBytes = 2 * 1024 * 1024;

    /// <summary>
    /// The maximum width and height of an uploaded picture in pixels.
    /// </summary>
    /// <remarks>Enough for the photos of phones; a decoded picture of this size takes 64 MiB of memory.</remarks>
    internal const int MaximumSourceDimension = 4096;

    /// <summary>
    /// The maximum memory in MiB which ImageSharp may allocate for one picture.
    /// </summary>
    private const int AllocationLimitMegabytes = 96;

    private static readonly SemaphoreSlim DecodeSemaphore = new(1, 1);

    private static readonly Configuration ImageConfiguration = CreateConfiguration();

    private static readonly PngEncoder Encoder = new()
    {
        ColorType = PngColorType.RgbWithAlpha,
        BitDepth = PngBitDepth.Bit8,
        CompressionLevel = PngCompressionLevel.BestCompression,
        SkipMetadata = true,
    };

    /// <summary>
    /// Processes an uploaded picture into an avatar.
    /// </summary>
    /// <param name="data">The uploaded file.</param>
    /// <param name="crop">
    /// The square to cut out of the picture, in its pixels as it is shown (upright, after the orientation of its metadata);
    /// <c>null</c> for the largest square around the centre.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The PNG of the avatar.</returns>
    /// <exception cref="AdminOperationException">With <see cref="AdminOperationErrorKind.InvalidInput"/>, if the file is too big, not a PNG, JPEG or WebP picture, too large or the crop rectangle doesn't fit.</exception>
    public static async ValueTask<byte[]> ProcessAsync(ReadOnlyMemory<byte> data, AvatarCrop? crop, CancellationToken cancellationToken)
    {
        if (data.IsEmpty)
        {
            throw new AdminOperationException("The file is empty.", AdminOperationErrorKind.InvalidInput);
        }

        if (data.Length > MaximumUploadBytes)
        {
            throw new AdminOperationException($"The file is larger than {MaximumUploadBytes / 1024 / 1024} MiB.", AdminOperationErrorKind.InvalidInput);
        }

        // The metadata is read for the orientation of photos (EXIF); it's dropped before the avatar is encoded. An embedded
        // ICC profile is only kept as bytes by the decoders and never parsed here.
        var options = new DecoderOptions { Configuration = ImageConfiguration, MaxFrames = 1 };
        await DecodeSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ImageInfo info;
            try
            {
                info = Image.Identify(options, data.Span);
            }
            catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException or NotSupportedException)
            {
                throw new AdminOperationException("The file is not a PNG, JPEG or WebP picture.", AdminOperationErrorKind.InvalidInput, ex);
            }

            if (info.Width < 1 || info.Height < 1 || info.Width > MaximumSourceDimension || info.Height > MaximumSourceDimension)
            {
                throw new AdminOperationException($"The picture must not be larger than {MaximumSourceDimension}x{MaximumSourceDimension} pixels.", AdminOperationErrorKind.InvalidInput);
            }

            Image<Rgba32> image;
            try
            {
                image = Image.Load<Rgba32>(options, data.Span);
            }
            catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException or NotSupportedException or InvalidMemoryOperationException)
            {
                throw new AdminOperationException("The file is not a PNG, JPEG or WebP picture.", AdminOperationErrorKind.InvalidInput, ex);
            }

            using (image)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // JPEG photos of phones are often stored sideways, with the orientation in their metadata. Browsers show
                // them upright, and the crop square is chosen on that view, so the orientation is applied first.
                image.Mutate(context => context.AutoOrient());
                var square = GetSquare(image.Width, image.Height, crop);
                image.Mutate(context => context
                    .Crop(square)
                    .Resize(new ResizeOptions { Size = new Size(Size, Size), Mode = ResizeMode.Stretch, Sampler = KnownResamplers.Lanczos3 }));
                image.Metadata.ExifProfile = null;
                image.Metadata.IptcProfile = null;
                image.Metadata.XmpProfile = null;
                image.Metadata.IccProfile = null;
                using var output = new MemoryStream();
                await image.SaveAsPngAsync(output, Encoder, cancellationToken).ConfigureAwait(false);
                return output.ToArray();
            }
        }
        finally
        {
            DecodeSemaphore.Release();
        }
    }

    /// <summary>
    /// Gets the square which is cut out of a picture.
    /// </summary>
    /// <param name="width">The width of the picture.</param>
    /// <param name="height">The height of the picture.</param>
    /// <param name="crop">The requested square; <c>null</c> for the largest square around the centre.</param>
    /// <returns>The square.</returns>
    private static Rectangle GetSquare(int width, int height, AvatarCrop? crop)
    {
        if (crop is not { } requested)
        {
            var side = Math.Min(width, height);
            return new Rectangle((width - side) / 2, (height - side) / 2, side, side);
        }

        if (requested.Size < 1 || requested.X < 0 || requested.Y < 0
            || (long)requested.X + requested.Size > width
            || (long)requested.Y + requested.Size > height)
        {
            throw new AdminOperationException("The crop square doesn't fit into the picture.", AdminOperationErrorKind.InvalidInput);
        }

        return new Rectangle(requested.X, requested.Y, requested.Size, requested.Size);
    }

    private static Configuration CreateConfiguration()
    {
        var configuration = new Configuration(new PngConfigurationModule(), new JpegConfigurationModule(), new WebpConfigurationModule())
        {
            MemoryAllocator = MemoryAllocator.Create(new MemoryAllocatorOptions { AllocationLimitMegabytes = AllocationLimitMegabytes }),
        };
        return configuration;
    }
}
