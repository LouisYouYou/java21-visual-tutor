using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Java21VisualTutorWpf.Packaging
{
    /// <summary>
    /// Native Windows MSIX Packaging, Brand Asset Generation &amp; Structural Verification Utility.
    /// Uses Microsoft's official built-in Windows 10/11 AppxPackaging.dll COM API
    /// (IAppxFactory / IAppxPackageWriter / IAppxPackageReader) — the exact same engine used by MakeAppx.exe —
    /// requiring zero external SDK downloads.
    /// </summary>
    public static class MsixPackager
    {
        private const string Sha256HashMethodUri = "http://www.w3.org/2001/04/xmlenc#sha256";

        // ---- Win32 / COM Interop for AppxPackaging.dll, shlwapi.dll, urlmon.dll ----

        [DllImport("urlmon.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int CreateUri(
            [MarshalAs(UnmanagedType.LPWStr)] string pwzURI,
            uint dwFlags,
            UIntPtr dwReserved,
            out IntPtr ppURI);

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SHCreateStreamOnFileEx(
            [MarshalAs(UnmanagedType.LPWStr)] string pszFile,
            uint grfMode,
            uint dwAttributes,
            [MarshalAs(UnmanagedType.Bool)] bool fCreate,
            IStream pstmTemplate,
            out IStream ppstm);

        private const uint STGM_READ = 0x00000000;
        private const uint STGM_WRITE = 0x00000001;
        private const uint STGM_READWRITE = 0x00000002;
        private const uint STGM_SHARE_DENY_NONE = 0x00000040;
        private const uint STGM_SHARE_EXCLUSIVE = 0x00000010;
        private const uint STGM_CREATE = 0x00001000;
        private const uint FILE_ATTRIBUTE_NORMAL = 0x00000080;

        private enum APPX_COMPRESSION_OPTION : uint
        {
            APPX_COMPRESSION_OPTION_NONE = 0,
            APPX_COMPRESSION_OPTION_NORMAL = 1,
            APPX_COMPRESSION_OPTION_MAXIMUM = 2,
            APPX_COMPRESSION_OPTION_FAST = 3,
            APPX_COMPRESSION_OPTION_SUPERFAST = 4
        }

        private enum APPX_FOOTPRINT_FILE_TYPE : uint
        {
            APPX_FOOTPRINT_FILE_TYPE_MANIFEST = 0,
            APPX_FOOTPRINT_FILE_TYPE_BLOCKMAP = 1,
            APPX_FOOTPRINT_FILE_TYPE_SIGNATURE = 2,
            APPX_FOOTPRINT_FILE_TYPE_CODEINTEGRITY = 3,
            APPX_FOOTPRINT_FILE_TYPE_CONTENTGROUPMAP = 4
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct APPX_PACKAGE_SETTINGS
        {
            [MarshalAs(UnmanagedType.Bool)]
            public bool forceZip32;
            public IntPtr hashMethod; // IUri*
        }

        [ComImport]
        [Guid("5842a140-ff9f-4166-8f5c-62f5b7b0c781")]
        private class AppxFactoryCoClass { }

        [ComImport]
        [Guid("beb94909-e451-438b-b5a7-d79e767b75d8")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAppxFactory
        {
            [PreserveSig]
            int CreatePackageWriter(
                IStream outputStream,
                ref APPX_PACKAGE_SETTINGS settings,
                out IAppxPackageWriter packageWriter);

            [PreserveSig]
            int CreatePackageReader(
                IStream inputStream,
                out IAppxPackageReader packageReader);

            [PreserveSig]
            int CreateManifestReader(
                IStream inputStream,
                out IAppxManifestReader manifestReader);

            [PreserveSig]
            int CreateBlockMapReader(
                IStream inputStream,
                out IntPtr blockMapReader);

            [PreserveSig]
            int CreateValidatedBlockMapReader(
                IStream blockMapStream,
                [MarshalAs(UnmanagedType.LPWStr)] string signatureFileName,
                out IntPtr blockMapReader);
        }

        [ComImport]
        [Guid("9099e33b-246f-41e4-881a-008eb613f858")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAppxPackageWriter
        {
            [PreserveSig]
            int AddPayloadFile(
                [MarshalAs(UnmanagedType.LPWStr)] string fileName,
                [MarshalAs(UnmanagedType.LPWStr)] string contentType,
                APPX_COMPRESSION_OPTION compressionOption,
                IStream inputStream);

            [PreserveSig]
            int Close(IStream manifest);
        }

        [ComImport]
        [Guid("b5c49650-99bc-481c-9a34-3d53a4106708")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAppxPackageReader
        {
            [PreserveSig]
            int GetBlockMap(out IntPtr blockMapReader);

            [PreserveSig]
            int GetFootprintFile(APPX_FOOTPRINT_FILE_TYPE type, out IAppxFile file);

            [PreserveSig]
            int GetPayloadFile([MarshalAs(UnmanagedType.LPWStr)] string fileName, out IAppxFile file);

            [PreserveSig]
            int GetPayloadFiles(out IAppxFilesEnumerator filesEnumerator);

            [PreserveSig]
            int GetManifest(out IAppxManifestReader manifestReader);
        }

        [ComImport]
        [Guid("4e1bd148-55a0-4480-a3d1-15544710637c")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAppxManifestReader
        {
            [PreserveSig]
            int GetPackageId(out IAppxManifestPackageId packageId);

            [PreserveSig]
            int GetProperties(out IntPtr packageProperties);

            [PreserveSig]
            int GetPackageDependencies(out IntPtr dependencies);

            [PreserveSig]
            int GetCapabilities(out uint capabilities);

            [PreserveSig]
            int GetResources(out IntPtr resources);

            [PreserveSig]
            int GetDeviceCapabilities(out IntPtr deviceCapabilities);

            [PreserveSig]
            int GetPrerequisite([MarshalAs(UnmanagedType.LPWStr)] string name, out ulong value);

            [PreserveSig]
            int GetApplications(out IntPtr applications);

            [PreserveSig]
            int GetStream(out IStream manifestStream);
        }

        [ComImport]
        [Guid("283ce2d7-7153-4a91-9649-7a0f7240945f")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAppxManifestPackageId
        {
            [PreserveSig]
            int GetName([MarshalAs(UnmanagedType.LPWStr)] out string name);

            [PreserveSig]
            int GetArchitecture(out uint architecture);

            [PreserveSig]
            int GetPublisher([MarshalAs(UnmanagedType.LPWStr)] out string publisher);

            [PreserveSig]
            int GetVersion(out ulong packageVersion);

            [PreserveSig]
            int GetResourceId([MarshalAs(UnmanagedType.LPWStr)] out string resourceId);

            [PreserveSig]
            int ComparePublisher([MarshalAs(UnmanagedType.LPWStr)] string other, [MarshalAs(UnmanagedType.Bool)] out bool isSame);

            [PreserveSig]
            int GetPackageFullName([MarshalAs(UnmanagedType.LPWStr)] out string packageFullName);

            [PreserveSig]
            int GetPackageFamilyName([MarshalAs(UnmanagedType.LPWStr)] out string packageFamilyName);
        }

        [ComImport]
        [Guid("91df827b-94fd-468f-827b-57f41b2f6f2e")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAppxFile
        {
            [PreserveSig]
            int GetCompressionOption(out APPX_COMPRESSION_OPTION compressionOption);

            [PreserveSig]
            int GetContentType([MarshalAs(UnmanagedType.LPWStr)] out string contentType);

            [PreserveSig]
            int GetName([MarshalAs(UnmanagedType.LPWStr)] out string fileName);

            [PreserveSig]
            int GetSize(out ulong size);

            [PreserveSig]
            int GetStream(out IStream stream);
        }

        [ComImport]
        [Guid("f007eeaf-9831-411c-9847-917cdc62d1fe")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAppxFilesEnumerator
        {
            [PreserveSig]
            int GetCurrent(out IAppxFile file);

            [PreserveSig]
            int GetHasCurrent([MarshalAs(UnmanagedType.Bool)] out bool hasCurrent);

            [PreserveSig]
            int MoveNext([MarshalAs(UnmanagedType.Bool)] out bool hasNext);
        }

        private static void CheckHr(int hr, string context)
        {
            if (hr < 0)
            {
                throw new COMException(string.Format("{0} failed with HRESULT 0x{1:X8}", context, hr), hr);
            }
        }

        // ---- Mode 1: High-DPI MSIX Brand Visual Assets Generator ----

        private static void GenerateAssets(string assetsDir)
        {
            Directory.CreateDirectory(assetsDir);

            // Standard MSIX Visual Assets (Store, Start Menu, Taskbar, Wide Tile, Large Tile, Splash Screen)
            RenderSquareBadge(Path.Combine(assetsDir, "StoreLogo.png"), 50, 50, false);
            RenderSquareBadge(Path.Combine(assetsDir, "Square44x44Logo.png"), 44, 44, false);
            RenderSquareBadge(Path.Combine(assetsDir, "Square150x150Logo.png"), 150, 150, true);
            RenderSquareBadge(Path.Combine(assetsDir, "Square310x310Logo.png"), 310, 310, true);
            RenderWideBanner(Path.Combine(assetsDir, "Wide310x150Logo.png"), 310, 150, false);
            RenderWideBanner(Path.Combine(assetsDir, "SplashScreen.png"), 620, 300, true);

            Console.WriteLine("ASSETS_GENERATED_OK: " + assetsDir);
        }

        private static GraphicsPath CreateRoundedRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2f;
            if (d <= 0.1f)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void DrawCoffeeCupMark(Graphics g, float cx, float cy, float size)
        {
            // Rounded glowing gradient badge behind the cup
            float half = size / 2f;
            var badgeRect = new RectangleF(cx - half, cy - half, size, size);
            using (var badgePath = CreateRoundedRect(badgeRect, size * 0.24f))
            using (var badgeBrush = new LinearGradientBrush(
                new PointF(badgeRect.Left, badgeRect.Top),
                new PointF(badgeRect.Right, badgeRect.Bottom),
                Color.FromArgb(56, 189, 248),
                Color.FromArgb(99, 102, 241)))
            {
                g.FillPath(badgeBrush, badgePath);
                using (var rimPen = new Pen(Color.FromArgb(120, 224, 242, 254), Math.Max(1f, size * 0.025f)))
                {
                    g.DrawPath(rimPen, badgePath);
                }
            }

            // Steam curves
            float u = size / 100f;
            using (var steamPen = new Pen(Color.FromArgb(245, 224, 242, 254), Math.Max(1.4f, 4.2f * u)))
            {
                steamPen.StartCap = LineCap.Round;
                steamPen.EndCap = LineCap.Round;
                g.DrawBezier(steamPen,
                    cx - 10 * u, cy - 12 * u,
                    cx - 16 * u, cy - 22 * u,
                    cx - 4 * u, cy - 26 * u,
                    cx - 8 * u, cy - 35 * u);
                g.DrawBezier(steamPen,
                    cx + 6 * u, cy - 12 * u,
                    cx + 0 * u, cy - 22 * u,
                    cx + 12 * u, cy - 26 * u,
                    cx + 8 * u, cy - 35 * u);
            }

            // Cup body
            var cupRect = new RectangleF(cx - 24 * u, cy - 6 * u, 42 * u, 30 * u);
            using (var cupPath = CreateRoundedRect(cupRect, 7 * u))
            using (var cupBrush = new SolidBrush(Color.White))
            {
                g.FillPath(cupBrush, cupPath);
            }

            // Cup handle
            using (var handlePen = new Pen(Color.White, Math.Max(1.6f, 5.2f * u)))
            {
                g.DrawArc(handlePen, cx + 12 * u, cy - 2 * u, 16 * u, 19 * u, -80, 165);
            }

            // Saucer
            using (var saucerBrush = new SolidBrush(Color.FromArgb(224, 242, 254)))
            {
                g.FillEllipse(saucerBrush, cx - 28 * u, cy + 25 * u, 54 * u, 8 * u);
            }
        }

        private static void RenderSquareBadge(string outPath, int width, int height, bool withLabel)
        {
            using (var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                // Deep slate-navy background
                using (var bg = new LinearGradientBrush(
                    new Point(0, 0), new Point(width, height),
                    Color.FromArgb(11, 17, 32), Color.FromArgb(21, 30, 49)))
                {
                    g.FillRectangle(bg, 0, 0, width, height);
                }

                // Subtle top-right radial highlight
                using (var glowPath = new GraphicsPath())
                {
                    glowPath.AddEllipse(-width * 0.1f, -height * 0.25f, width * 1.2f, height * 1.1f);
                    using (var glow = new PathGradientBrush(glowPath))
                    {
                        glow.CenterColor = Color.FromArgb(40, 56, 189, 248);
                        glow.SurroundColors = new[] { Color.FromArgb(0, 56, 189, 248) };
                        g.FillEllipse(glow, -width * 0.1f, -height * 0.25f, width * 1.2f, height * 1.1f);
                    }
                }

                float iconSize = withLabel ? width * 0.50f : width * 0.78f;
                float iconCy = withLabel ? height * 0.42f : height * 0.50f;
                DrawCoffeeCupMark(g, width / 2f, iconCy, iconSize);

                if (withLabel)
                {
                    float fontSize = Math.Max(10f, width * 0.105f);
                    using (var f = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var br = new SolidBrush(Color.FromArgb(248, 250, 252)))
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.DrawString("JAVA 21", f, br, new RectangleF(0, height * 0.71f, width, height * 0.16f), sf);
                    }

                    if (width >= 200)
                    {
                        using (var subF = new Font("Segoe UI", width * 0.055f, FontStyle.Regular, GraphicsUnit.Pixel))
                        using (var subBr = new SolidBrush(Color.FromArgb(125, 211, 252)))
                        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        {
                            g.DrawString("VISUAL TUTOR", subF, subBr, new RectangleF(0, height * 0.84f, width, height * 0.12f), sf);
                        }
                    }
                }

                bmp.Save(outPath, ImageFormat.Png);
            }
        }

        private static void RenderWideBanner(string outPath, int width, int height, bool isSplash)
        {
            using (var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                using (var bg = new LinearGradientBrush(
                    new Point(0, 0), new Point(width, height),
                    Color.FromArgb(9, 15, 29), Color.FromArgb(23, 37, 64)))
                {
                    g.FillRectangle(bg, 0, 0, width, height);
                }

                // Accent border strip at top
                using (var bar = new LinearGradientBrush(
                    new Point(0, 0), new Point(width, 0),
                    Color.FromArgb(56, 189, 248), Color.FromArgb(129, 140, 248)))
                {
                    g.FillRectangle(bar, 0, 0, width, isSplash ? 5 : 3);
                }

                float iconSize = isSplash ? 108f : 76f;
                float iconCx = isSplash ? width * 0.21f : width * 0.22f;
                float iconCy = height * 0.50f;
                DrawCoffeeCupMark(g, iconCx, iconCy, iconSize);

                float textLeft = iconCx + iconSize * 0.68f;
                float textWidth = width - textLeft - (isSplash ? 32f : 14f);

                using (var titleF = new Font("Segoe UI", isSplash ? 34f : 18f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var titleBr = new SolidBrush(Color.FromArgb(248, 250, 252)))
                {
                    g.DrawString("Java21 Visual Tutor", titleF, titleBr, new RectangleF(textLeft, height * 0.24f, textWidth, height * 0.28f));
                }

                using (var subF = new Font("Microsoft JhengHei UI", isSplash ? 17f : 11f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var subBr = new SolidBrush(Color.FromArgb(125, 211, 252)))
                {
                    g.DrawString("Java 21 互動圖視化學習導師", subF, subBr, new RectangleF(textLeft, height * 0.51f, textWidth, height * 0.20f));
                }

                using (var metaF = new Font("Segoe UI", isSplash ? 13f : 9.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (var metaBr = new SolidBrush(Color.FromArgb(148, 163, 184)))
                {
                    string meta = isSplash
                        ? "逐行深度詳解  ·  UML 2.5  ·  Stack/Heap  ·  SM-2 智慧記憶"
                        : "UML 2.5 · Stack/Heap · SM-2";
                    g.DrawString(meta, metaF, metaBr, new RectangleF(textLeft, height * 0.70f, textWidth, height * 0.18f));
                }

                bmp.Save(outPath, ImageFormat.Png);
            }
        }

        // ---- Mode 2: Official Windows AppxPackaging.dll MSIX Packer ----

        private static string GetContentType(string relPath)
        {
            string ext = Path.GetExtension(relPath).ToLowerInvariant();
            switch (ext)
            {
                case ".exe":
                case ".dll":
                    return "application/x-msdownload";
                case ".png":
                    return "image/png";
                case ".ico":
                    return "image/x-icon";
                case ".xml":
                    return "application/xml";
                case ".json":
                    return "application/json";
                case ".txt":
                case ".md":
                    return "text/plain";
                case ".pri":
                    return "application/vnd.ms-appx.pri";
                default:
                    return "application/octet-stream";
            }
        }

        private static APPX_COMPRESSION_OPTION GetCompressionOption(string relPath)
        {
            string ext = Path.GetExtension(relPath).ToLowerInvariant();
            if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".zip" || ext == ".gz")
            {
                return APPX_COMPRESSION_OPTION.APPX_COMPRESSION_OPTION_NONE;
            }
            return APPX_COMPRESSION_OPTION.APPX_COMPRESSION_OPTION_NORMAL;
        }

        private static void PackMsix(string stagingDir, string outputMsix)
        {
            stagingDir = Path.GetFullPath(stagingDir);
            outputMsix = Path.GetFullPath(outputMsix);

            string manifestPath = Path.Combine(stagingDir, "AppxManifest.xml");
            if (!File.Exists(manifestPath))
            {
                throw new FileNotFoundException("Staging directory does not contain AppxManifest.xml", manifestPath);
            }

            string outDir = Path.GetDirectoryName(outputMsix);
            if (!string.IsNullOrEmpty(outDir)) Directory.CreateDirectory(outDir);
            if (File.Exists(outputMsix)) File.Delete(outputMsix);

            IntPtr hashUri = IntPtr.Zero;
            IStream outStream = null;
            IStream manifestStream = null;
            IAppxFactory factory = null;
            IAppxPackageWriter writer = null;

            try
            {
                CheckHr(CreateUri(Sha256HashMethodUri, 0, UIntPtr.Zero, out hashUri), "CreateUri(SHA256)");
                CheckHr(SHCreateStreamOnFileEx(
                    outputMsix,
                    STGM_CREATE | STGM_WRITE | STGM_SHARE_EXCLUSIVE,
                    FILE_ATTRIBUTE_NORMAL,
                    true,
                    null,
                    out outStream), "SHCreateStreamOnFileEx(outputMsix)");

                factory = (IAppxFactory)new AppxFactoryCoClass();
                var settings = new APPX_PACKAGE_SETTINGS
                {
                    forceZip32 = false,
                    hashMethod = hashUri
                };

                CheckHr(factory.CreatePackageWriter(outStream, ref settings, out writer), "IAppxFactory.CreatePackageWriter");

                string[] allFiles = Directory.GetFiles(stagingDir, "*", SearchOption.AllDirectories);
                Array.Sort(allFiles, StringComparer.OrdinalIgnoreCase);

                int payloadCount = 0;
                foreach (string fullPath in allFiles)
                {
                    string rel = fullPath.Substring(stagingDir.Length).TrimStart('\\', '/');
                    // Skip footprint files handled automatically by AppxPackaging.dll
                    if (rel.Equals("AppxManifest.xml", StringComparison.OrdinalIgnoreCase) ||
                        rel.Equals("AppxBlockMap.xml", StringComparison.OrdinalIgnoreCase) ||
                        rel.Equals("AppxSignature.p7x", StringComparison.OrdinalIgnoreCase) ||
                        rel.Equals("[Content_Types].xml", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string contentType = GetContentType(rel);
                    APPX_COMPRESSION_OPTION comp = GetCompressionOption(rel);

                    IStream fileStream = null;
                    try
                    {
                        CheckHr(SHCreateStreamOnFileEx(
                            fullPath,
                            STGM_READ | STGM_SHARE_DENY_NONE,
                            FILE_ATTRIBUTE_NORMAL,
                            false,
                            null,
                            out fileStream), "SHCreateStreamOnFileEx(" + rel + ")");

                        CheckHr(writer.AddPayloadFile(rel, contentType, comp, fileStream), "AddPayloadFile(" + rel + ")");
                        payloadCount++;
                        Console.WriteLine("  + Payload: " + rel + " (" + contentType + ")");
                    }
                    finally
                    {
                        if (fileStream != null) Marshal.ReleaseComObject(fileStream);
                    }
                }

                CheckHr(SHCreateStreamOnFileEx(
                    manifestPath,
                    STGM_READ | STGM_SHARE_DENY_NONE,
                    FILE_ATTRIBUTE_NORMAL,
                    false,
                    null,
                    out manifestStream), "SHCreateStreamOnFileEx(AppxManifest.xml)");

                // Close validates AppxManifest.xml against official Windows schemas and writes AppxBlockMap.xml & [Content_Types].xml
                CheckHr(writer.Close(manifestStream), "IAppxPackageWriter.Close(AppxManifest.xml)");
                outStream.Commit(0);

                Console.WriteLine("MSIX_PACKED_OK: " + outputMsix + " (PayloadFiles=" + payloadCount + ")");
            }
            finally
            {
                if (manifestStream != null) Marshal.ReleaseComObject(manifestStream);
                if (writer != null) Marshal.ReleaseComObject(writer);
                if (factory != null) Marshal.ReleaseComObject(factory);
                if (outStream != null) Marshal.ReleaseComObject(outStream);
                if (hashUri != IntPtr.Zero) Marshal.Release(hashUri);
            }
        }

        // ---- Mode 3: Official Windows AppxPackaging.dll MSIX Verifier ----

        private static string FormatArch(uint arch)
        {
            switch (arch)
            {
                case 0: return "x86";
                case 5: return "arm";
                case 9: return "x64";
                case 11: return "neutral";
                case 12: return "arm64";
                default: return "arch(" + arch + ")";
            }
        }

        private static string FormatVersion(ulong ver)
        {
            ushort major = (ushort)((ver >> 48) & 0xFFFF);
            ushort minor = (ushort)((ver >> 32) & 0xFFFF);
            ushort build = (ushort)((ver >> 16) & 0xFFFF);
            ushort rev = (ushort)(ver & 0xFFFF);
            return string.Format("{0}.{1}.{2}.{3}", major, minor, build, rev);
        }

        private static void VerifyMsix(string msixPath, bool requireSignature)
        {
            msixPath = Path.GetFullPath(msixPath);
            if (!File.Exists(msixPath))
            {
                throw new FileNotFoundException("MSIX file not found", msixPath);
            }

            IStream inStream = null;
            IAppxFactory factory = null;
            IAppxPackageReader reader = null;
            IAppxManifestReader manifestReader = null;
            IAppxManifestPackageId pkgId = null;
            IAppxFilesEnumerator filesEnum = null;

            try
            {
                CheckHr(SHCreateStreamOnFileEx(
                    msixPath,
                    STGM_READ | STGM_SHARE_DENY_NONE,
                    FILE_ATTRIBUTE_NORMAL,
                    false,
                    null,
                    out inStream), "SHCreateStreamOnFileEx(verify)");

                factory = (IAppxFactory)new AppxFactoryCoClass();
                CheckHr(factory.CreatePackageReader(inStream, out reader), "IAppxFactory.CreatePackageReader");
                CheckHr(reader.GetManifest(out manifestReader), "IAppxPackageReader.GetManifest");
                CheckHr(manifestReader.GetPackageId(out pkgId), "IAppxManifestReader.GetPackageId");

                string name, publisher, fullName, familyName;
                uint arch;
                ulong ver;
                CheckHr(pkgId.GetName(out name), "GetName");
                CheckHr(pkgId.GetPublisher(out publisher), "GetPublisher");
                CheckHr(pkgId.GetArchitecture(out arch), "GetArchitecture");
                CheckHr(pkgId.GetVersion(out ver), "GetVersion");
                CheckHr(pkgId.GetPackageFullName(out fullName), "GetPackageFullName");
                CheckHr(pkgId.GetPackageFamilyName(out familyName), "GetPackageFamilyName");

                Console.WriteLine("  PackageName      : " + name);
                Console.WriteLine("  Publisher        : " + publisher);
                Console.WriteLine("  Version          : " + FormatVersion(ver));
                Console.WriteLine("  Architecture     : " + FormatArch(arch));
                Console.WriteLine("  PackageFullName  : " + fullName);
                Console.WriteLine("  PackageFamilyName: " + familyName);

                // Verify BlockMap footprint
                IAppxFile blockMapFile;
                CheckHr(reader.GetFootprintFile(APPX_FOOTPRINT_FILE_TYPE.APPX_FOOTPRINT_FILE_TYPE_BLOCKMAP, out blockMapFile), "GetFootprintFile(BlockMap)");
                ulong bmSize;
                CheckHr(blockMapFile.GetSize(out bmSize), "BlockMap.GetSize");
                Marshal.ReleaseComObject(blockMapFile);
                Console.WriteLine("  AppxBlockMap.xml : OK (" + bmSize + " bytes)");

                // Verify Signature footprint (AppxSignature.p7x)
                IAppxFile sigFile;
                int sigHr = reader.GetFootprintFile(APPX_FOOTPRINT_FILE_TYPE.APPX_FOOTPRINT_FILE_TYPE_SIGNATURE, out sigFile);
                if (sigHr >= 0 && sigFile != null)
                {
                    ulong sigSize;
                    CheckHr(sigFile.GetSize(out sigSize), "Signature.GetSize");
                    Marshal.ReleaseComObject(sigFile);
                    Console.WriteLine("  AppxSignature.p7x: OK (" + sigSize + " bytes)");
                }
                else
                {
                    Console.WriteLine("  AppxSignature.p7x: NOT PRESENT (unsigned)");
                    if (requireSignature)
                    {
                        throw new Exception("MSIX signature (AppxSignature.p7x) is required but missing!");
                    }
                }

                // Enumerate and verify every payload file stream
                CheckHr(reader.GetPayloadFiles(out filesEnum), "GetPayloadFiles");
                bool hasCurrent;
                CheckHr(filesEnum.GetHasCurrent(out hasCurrent), "GetHasCurrent");
                var foundPayloads = new List<string>();
                while (hasCurrent)
                {
                    IAppxFile file;
                    CheckHr(filesEnum.GetCurrent(out file), "GetCurrent");
                    try
                    {
                        string fname, ctype;
                        ulong fsize;
                        CheckHr(file.GetName(out fname), "file.GetName");
                        CheckHr(file.GetContentType(out ctype), "file.GetContentType");
                        CheckHr(file.GetSize(out fsize), "file.GetSize");
                        foundPayloads.Add(fname);
                        Console.WriteLine(string.Format("  Payload OK       : {0} ({1} bytes, {2})", fname, fsize, ctype));
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(file);
                    }
                    CheckHr(filesEnum.MoveNext(out hasCurrent), "MoveNext");
                }

                if (foundPayloads.Count < 7)
                {
                    throw new Exception("Expected at least 7 payload files (exe + 6 PNG assets), found " + foundPayloads.Count);
                }

                Console.WriteLine("MSIX_VERIFIED_OK: " + fullName + " (PayloadFiles=" + foundPayloads.Count + ")");
            }
            finally
            {
                if (filesEnum != null) Marshal.ReleaseComObject(filesEnum);
                if (pkgId != null) Marshal.ReleaseComObject(pkgId);
                if (manifestReader != null) Marshal.ReleaseComObject(manifestReader);
                if (reader != null) Marshal.ReleaseComObject(reader);
                if (factory != null) Marshal.ReleaseComObject(factory);
                if (inStream != null) Marshal.ReleaseComObject(inStream);
            }
        }

        // ---- Win32 / mssign32.dll Authenticode Signing with APPX_SIP_CLIENT_DATA ----

        private const uint SIGNER_SUBJECT_FILE = 0x01;
        private const uint SIGNER_CERT_STORE = 0x02;
        private const uint SIGNER_CERT_POLICY_CHAIN = 0x02;
        private const uint SIGNER_NO_ATTR = 0x00;
        private const uint CALG_SHA_256 = 0x0000800C;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SIGNER_FILE_INFO
        {
            public uint cbSize;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string pwszFileName;
            public IntPtr hFile;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIGNER_SUBJECT_INFO
        {
            public uint cbSize;
            public IntPtr pdwIndex;
            public uint dwSubjectChoice;
            public IntPtr pSignerFileInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIGNER_CERT_STORE_INFO
        {
            public uint cbSize;
            public IntPtr pSigningCert;
            public uint dwCertPolicy;
            public IntPtr hCertStore;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIGNER_CERT
        {
            public uint cbSize;
            public uint dwCertChoice;
            public IntPtr pCertStoreInfo;
            public IntPtr hwnd;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIGNER_SIGNATURE_INFO
        {
            public uint cbSize;
            public uint algidHash;
            public uint dwAttrChoice;
            public IntPtr pAttrAuthcode;
            public IntPtr psAuthenticated;
            public IntPtr psUnauthenticated;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIGNER_SIGN_EX2_PARAMS
        {
            public uint dwFlags;
            public IntPtr pSubjectInfo;
            public IntPtr pSigningCert;
            public IntPtr pSignatureInfo;
            public IntPtr pProviderInfo;
            public uint dwTimestampFlags;
            public IntPtr pszAlgorithmOid;
            public IntPtr pwszTimestampURL;
            public IntPtr pCryptAttrs;
            public IntPtr pSipData;
            public IntPtr pSignerContext;
            public IntPtr pCryptoPolicy;
            public IntPtr pReserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct APPX_SIP_CLIENT_DATA
        {
            public IntPtr pSignerParams;
            public IntPtr pAppxSipState;
        }

        [DllImport("mssign32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int SignerSignEx2(
            uint dwFlags,
            IntPtr pSubjectInfo,
            IntPtr pSignerCert,
            IntPtr pSignatureInfo,
            IntPtr pProviderInfo,
            uint dwTimestampFlags,
            [MarshalAs(UnmanagedType.LPStr)] string pszTimestampAlgorithmOid,
            [MarshalAs(UnmanagedType.LPWStr)] string pwszHttpTimeStamp,
            IntPtr pCryptAttrs,
            IntPtr pSipData,
            out IntPtr ppSignerContext,
            IntPtr pCryptoPolicy,
            IntPtr pReserved);

        [DllImport("mssign32.dll", SetLastError = true)]
        private static extern int SignerFreeSignerContext(IntPtr pSignerContext);

        // ---- Mode 4: In-Memory Standards-Compliant X.509 v3 MSIX Code-Signing Certificate Generator ----

        private static void CreateCodeSigningCert(string subject, string pfxPath, string cerPath, string password)
        {
            pfxPath = Path.GetFullPath(pfxPath);
            cerPath = Path.GetFullPath(cerPath);
            string pfxDir = Path.GetDirectoryName(pfxPath);
            string cerDir = Path.GetDirectoryName(cerPath);
            if (!string.IsNullOrEmpty(pfxDir)) Directory.CreateDirectory(pfxDir);
            if (!string.IsNullOrEmpty(cerDir)) Directory.CreateDirectory(cerDir);

            using (var rsa = new RSACng(2048))
            {
                var req = new CertificateRequest(
                    new X500DistinguishedName(subject),
                    rsa,
                    HashAlgorithmName.SHA256,
                    RSASignaturePadding.Pkcs1);

                // Exact Microsoft MSIX code-signing certificate constraints:
                // BasicConstraints (CA=false, critical), KeyUsage (DigitalSignature, critical), EKU (Code Signing 1.3.6.1.5.5.7.3.3)
                req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
                req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
                var eku = new OidCollection();
                eku.Add(new Oid("1.3.6.1.5.5.7.3.3", "Code Signing"));
                req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(eku, false));
                req.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(req.PublicKey, false));

                DateTimeOffset now = DateTimeOffset.UtcNow;
                using (X509Certificate2 cert = req.CreateSelfSigned(now.AddDays(-1), now.AddYears(5)))
                {
                    byte[] pfxBytes = cert.Export(X509ContentType.Pfx, password);
                    byte[] cerBytes = cert.Export(X509ContentType.Cert);
                    File.WriteAllBytes(pfxPath, pfxBytes);
                    File.WriteAllBytes(cerPath, cerBytes);
                    Console.WriteLine("CERT_CREATED_OK: Subject=" + cert.Subject + " | Thumbprint=" + cert.Thumbprint + " | NotAfter=" + cert.NotAfter.ToString("yyyy-MM-dd"));
                }
            }
        }

        // ---- Mode 5: Official Windows AppxSip.dll MSIX Digital Signer (SignerSignEx2 + APPX_SIP_CLIENT_DATA) ----

        private static void SignMsix(string msixPath, string pfxPath, string password)
        {
            msixPath = Path.GetFullPath(msixPath);
            pfxPath = Path.GetFullPath(pfxPath);
            if (!File.Exists(msixPath)) throw new FileNotFoundException("MSIX file not found", msixPath);
            if (!File.Exists(pfxPath)) throw new FileNotFoundException("PFX file not found", pfxPath);

            X509Certificate2 cert = null;
            try
            {
                // Prefer EphemeralKeySet (zero CNG file-store writes); fall back to Exportable if needed
                try
                {
                    cert = new X509Certificate2(pfxPath, password, X509KeyStorageFlags.EphemeralKeySet | X509KeyStorageFlags.Exportable);
                }
                catch
                {
                    cert = new X509Certificate2(pfxPath, password, X509KeyStorageFlags.Exportable);
                }

                IntPtr pIndex = IntPtr.Zero;
                IntPtr pFileInfo = IntPtr.Zero;
                IntPtr pSubjectInfo = IntPtr.Zero;
                IntPtr pCertStoreInfo = IntPtr.Zero;
                IntPtr pSignerCert = IntPtr.Zero;
                IntPtr pSignatureInfo = IntPtr.Zero;
                IntPtr pSignerParams = IntPtr.Zero;
                IntPtr pSipClientData = IntPtr.Zero;
                IntPtr pSignerContextPtr = IntPtr.Zero;
                IntPtr pSignerContext = IntPtr.Zero;

                try
                {
                    pIndex = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(uint)));
                    Marshal.WriteInt32(pIndex, 0);

                    var fileInfo = new SIGNER_FILE_INFO
                    {
                        cbSize = (uint)Marshal.SizeOf(typeof(SIGNER_FILE_INFO)),
                        pwszFileName = msixPath,
                        hFile = IntPtr.Zero
                    };
                    pFileInfo = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SIGNER_FILE_INFO)));
                    Marshal.StructureToPtr(fileInfo, pFileInfo, false);

                    var subjectInfo = new SIGNER_SUBJECT_INFO
                    {
                        cbSize = (uint)Marshal.SizeOf(typeof(SIGNER_SUBJECT_INFO)),
                        pdwIndex = pIndex,
                        dwSubjectChoice = SIGNER_SUBJECT_FILE,
                        pSignerFileInfo = pFileInfo
                    };
                    pSubjectInfo = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SIGNER_SUBJECT_INFO)));
                    Marshal.StructureToPtr(subjectInfo, pSubjectInfo, false);

                    var certStoreInfo = new SIGNER_CERT_STORE_INFO
                    {
                        cbSize = (uint)Marshal.SizeOf(typeof(SIGNER_CERT_STORE_INFO)),
                        pSigningCert = cert.Handle,
                        dwCertPolicy = SIGNER_CERT_POLICY_CHAIN,
                        hCertStore = IntPtr.Zero
                    };
                    pCertStoreInfo = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SIGNER_CERT_STORE_INFO)));
                    Marshal.StructureToPtr(certStoreInfo, pCertStoreInfo, false);

                    var signerCert = new SIGNER_CERT
                    {
                        cbSize = (uint)Marshal.SizeOf(typeof(SIGNER_CERT)),
                        dwCertChoice = SIGNER_CERT_STORE,
                        pCertStoreInfo = pCertStoreInfo,
                        hwnd = IntPtr.Zero
                    };
                    pSignerCert = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SIGNER_CERT)));
                    Marshal.StructureToPtr(signerCert, pSignerCert, false);

                    var sigInfo = new SIGNER_SIGNATURE_INFO
                    {
                        cbSize = (uint)Marshal.SizeOf(typeof(SIGNER_SIGNATURE_INFO)),
                        algidHash = CALG_SHA_256,
                        dwAttrChoice = SIGNER_NO_ATTR,
                        pAttrAuthcode = IntPtr.Zero,
                        psAuthenticated = IntPtr.Zero,
                        psUnauthenticated = IntPtr.Zero
                    };
                    pSignatureInfo = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SIGNER_SIGNATURE_INFO)));
                    Marshal.StructureToPtr(sigInfo, pSignatureInfo, false);

                    pSignerContextPtr = Marshal.AllocHGlobal(IntPtr.Size);
                    Marshal.WriteIntPtr(pSignerContextPtr, IntPtr.Zero);

                    pSignerParams = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SIGNER_SIGN_EX2_PARAMS)));
                    pSipClientData = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(APPX_SIP_CLIENT_DATA)));

                    var signerParams = new SIGNER_SIGN_EX2_PARAMS
                    {
                        dwFlags = 0,
                        pSubjectInfo = pSubjectInfo,
                        pSigningCert = pSignerCert,
                        pSignatureInfo = pSignatureInfo,
                        pProviderInfo = IntPtr.Zero,
                        dwTimestampFlags = 0,
                        pszAlgorithmOid = IntPtr.Zero,
                        pwszTimestampURL = IntPtr.Zero,
                        pCryptAttrs = IntPtr.Zero,
                        pSipData = pSipClientData,
                        pSignerContext = pSignerContextPtr,
                        pCryptoPolicy = IntPtr.Zero,
                        pReserved = IntPtr.Zero
                    };
                    Marshal.StructureToPtr(signerParams, pSignerParams, false);

                    var sipData = new APPX_SIP_CLIENT_DATA
                    {
                        pSignerParams = pSignerParams,
                        pAppxSipState = IntPtr.Zero
                    };
                    Marshal.StructureToPtr(sipData, pSipClientData, false);

                    int hr = SignerSignEx2(
                        0,
                        pSubjectInfo,
                        pSignerCert,
                        pSignatureInfo,
                        IntPtr.Zero,
                        0,
                        null,
                        null,
                        IntPtr.Zero,
                        pSipClientData,
                        out pSignerContext,
                        IntPtr.Zero,
                        IntPtr.Zero);

                    // Always release AppxSip COM state returned inside APPX_SIP_CLIENT_DATA
                    var updatedSip = (APPX_SIP_CLIENT_DATA)Marshal.PtrToStructure(pSipClientData, typeof(APPX_SIP_CLIENT_DATA));
                    if (updatedSip.pAppxSipState != IntPtr.Zero)
                    {
                        Marshal.Release(updatedSip.pAppxSipState);
                    }

                    CheckHr(hr, "SignerSignEx2(AppxSip)");

                    Console.WriteLine("MSIX_SIGNED_OK: " + msixPath + " | Signer=" + cert.Subject + " | Thumbprint=" + cert.Thumbprint + " | Hash=SHA256");
                }
                finally
                {
                    if (pSignerContext != IntPtr.Zero)
                    {
                        try { SignerFreeSignerContext(pSignerContext); } catch { }
                    }
                    if (pFileInfo != IntPtr.Zero)
                    {
                        Marshal.DestroyStructure(pFileInfo, typeof(SIGNER_FILE_INFO));
                        Marshal.FreeHGlobal(pFileInfo);
                    }
                    if (pIndex != IntPtr.Zero) Marshal.FreeHGlobal(pIndex);
                    if (pSubjectInfo != IntPtr.Zero) Marshal.FreeHGlobal(pSubjectInfo);
                    if (pCertStoreInfo != IntPtr.Zero) Marshal.FreeHGlobal(pCertStoreInfo);
                    if (pSignerCert != IntPtr.Zero) Marshal.FreeHGlobal(pSignerCert);
                    if (pSignatureInfo != IntPtr.Zero) Marshal.FreeHGlobal(pSignatureInfo);
                    if (pSignerContextPtr != IntPtr.Zero) Marshal.FreeHGlobal(pSignerContextPtr);
                    if (pSignerParams != IntPtr.Zero) Marshal.FreeHGlobal(pSignerParams);
                    if (pSipClientData != IntPtr.Zero) Marshal.FreeHGlobal(pSipClientData);
                }
            }
            finally
            {
                if (cert != null) cert.Dispose();
            }
        }

        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                if (args == null || args.Length < 2)
                {
                    Console.WriteLine("Usage:");
                    Console.WriteLine("  MsixPackager.exe --generate-assets <assetsDir>");
                    Console.WriteLine("  MsixPackager.exe --pack <stagingDir> <outputMsix>");
                    Console.WriteLine("  MsixPackager.exe --verify <msixPath> [--require-signature]");
                    Console.WriteLine("  MsixPackager.exe --create-cert <subject> <pfxPath> <cerPath> <password>");
                    Console.WriteLine("  MsixPackager.exe --sign <msixPath> <pfxPath> <password>");
                    return 2;
                }

                string mode = args[0];
                if (mode == "--generate-assets")
                {
                    GenerateAssets(args[1]);
                    return 0;
                }
                if (mode == "--pack" && args.Length >= 3)
                {
                    PackMsix(args[1], args[2]);
                    return 0;
                }
                if (mode == "--verify")
                {
                    bool reqSig = args.Length >= 3 && args[2] == "--require-signature";
                    VerifyMsix(args[1], reqSig);
                    return 0;
                }
                if (mode == "--create-cert" && args.Length >= 5)
                {
                    CreateCodeSigningCert(args[1], args[2], args[3], args[4]);
                    return 0;
                }
                if (mode == "--sign" && args.Length >= 4)
                {
                    SignMsix(args[1], args[2], args[3]);
                    return 0;
                }

                Console.Error.WriteLine("Unknown arguments.");
                return 2;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("MSIX_ERROR: " + ex);
                return 1;
            }
        }
    }
}
