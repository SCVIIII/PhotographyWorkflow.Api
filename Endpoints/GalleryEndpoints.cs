using Aliyun.OSS;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using PhotographyWorkflow.Api.Models;
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace PhotographyWorkflow.Api.Endpoints
{
    public static class GalleryEndpoints
    {
        public static void MapGalleryEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/photos");

            // 1. 获取画廊照片列表
            group.MapGet("/list", (string album, IOptions<OssOptions> options, OssClient ossClient) =>
            {
                var config = options.Value;
                var listRequest = new ListObjectsRequest(config.BucketName) { Prefix = $"{album}/" };
                var result = ossClient.ListObjects(listRequest);

                var photos = result.ObjectSummaries
                    .Where(obj => !obj.Key.EndsWith("/"))
                    .Select(obj =>
                    {
                        var thumbReq = new GeneratePresignedUriRequest(config.BucketName, obj.Key, SignHttpMethod.Get)
                        { Expiration = DateTime.Now.AddHours(2), Process = "image/resize,m_lfit,w_600/quality,q_80" };

                        var displayReq = new GeneratePresignedUriRequest(config.BucketName, obj.Key, SignHttpMethod.Get)
                        { Expiration = DateTime.Now.AddHours(2), Process = "image/resize,m_lfit,w_1920/quality,q_95" };

                        var downloadReq = new GeneratePresignedUriRequest(config.BucketName, obj.Key, SignHttpMethod.Get)
                        {
                            Expiration = DateTime.Now.AddHours(2),
                            ResponseHeaders = new ResponseHeaderOverrides { ContentDisposition = $"attachment; filename={Path.GetFileName(obj.Key)}" }
                        };

                        return new
                        {
                            key = obj.Key,
                            thumbUrl = ossClient.GeneratePresignedUri(thumbReq).ToString(),
                            displayUrl = ossClient.GeneratePresignedUri(displayReq).ToString(),
                            downloadUrl = ossClient.GeneratePresignedUri(downloadReq).ToString()
                        };
                    });

                return Results.Ok(photos); // 💡 必须有这一句，否则前端会报 JSON 错误
            });

            // 2. 一键打包下载
            group.MapGet("/download-all", async (string album, IOptions<OssOptions> options, OssClient ossClient, HttpContext context) =>
            {
                var syncIoFeature = context.Features.Get<IHttpBodyControlFeature>();
                if (syncIoFeature != null) syncIoFeature.AllowSynchronousIO = true;

                var config = options.Value;
                var listRequest = new ListObjectsRequest(config.BucketName) { Prefix = $"{album}/" };
                var result = ossClient.ListObjects(listRequest);
                var photos = result.ObjectSummaries.Where(obj => !obj.Key.EndsWith("/")).ToList();

                if (!photos.Any())
                {
                    context.Response.StatusCode = 404;
                    await context.Response.WriteAsync("相册为空或已过期");
                    return;
                }

                context.Response.ContentType = "application/zip";
                string zipFileName = $"{album}_棠屿朝夕_精修交付.zip";
                context.Response.Headers.Append("Content-Disposition", $"attachment; filename*=UTF-8''{Uri.EscapeDataString(zipFileName)}");

                using (var zipArchive = new ZipArchive(context.Response.Body, ZipArchiveMode.Create, leaveOpen: true))
                {
                    foreach (var photo in photos)
                    {
                        var entryName = Path.GetFileName(photo.Key);
                        var entry = zipArchive.CreateEntry(entryName, CompressionLevel.Fastest);
                        using (var entryStream = entry.Open())
                        {
                            var ossObject = ossClient.GetObject(config.BucketName, photo.Key);
                            using (var ossStream = ossObject.Content)
                            {
                                await ossStream.CopyToAsync(entryStream);
                            }
                        }
                    }
                }
            });
        }
    }
}