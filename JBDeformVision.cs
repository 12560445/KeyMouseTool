using System;
using System.Collections.Generic;
using System.Linq;
using OpenCvSharp;

namespace JBDeformVision
{
    public static class FeatureMatcher
    {
        private sealed class CachedFeature : IDisposable
        {
            public KeyPoint[] KeyPoints;
            public Mat Descriptors;
            public void Dispose() { if (Descriptors != null) Descriptors.Dispose(); }
        }

        private static readonly Dictionary<string, CachedFeature> _tplCache = new Dictionary<string, CachedFeature>();

        private static long ComputeHash(byte[] data, int w, int h, string algo)
        {
            long hash = 1469598103934665603L ^ w ^ ((long)h << 16) ^ algo.GetHashCode();
            int step = Math.Max(1, data.Length / 2048);
            for (int i = 0; i < data.Length; i += step) hash = (hash ^ data[i]) * 1099511628211L;
            return hash;
        }

        private static void ExtractFeatures(Mat gray, string algo, out KeyPoint[] kps, Mat desc)
        {
            if (algo == "ORB")
            {
                using (var orb = ORB.Create(1500, 1.2f, 8)) orb.DetectAndCompute(gray, null, out kps, desc);
            }
            else
            {
                using (var akaze = AKAZE.Create()) akaze.DetectAndCompute(gray, null, out kps, desc);
            }
        }

        public static bool MatchTemplate(
            byte[] srcData, int srcW, int srcH, int srcStride, int channels,
            byte[] tplData, int tplW, int tplH, int tplStride,
            byte[] alphaMask, int methodId,
            out double maxSim, out int bestX, out int bestY)
        {
            maxSim = 0.0; bestX = 0; bestY = 0;
            if (srcData == null || tplData == null || srcW < tplW || srcH < tplH || tplW < 1 || tplH < 1) return false;
            MatType mt = channels == 1 ? MatType.CV_8UC1 : MatType.CV_8UC3;
            var mode = methodId == 1 ? TemplateMatchModes.SqDiffNormed : (methodId == 2 ? TemplateMatchModes.CCorrNormed : TemplateMatchModes.CCoeffNormed);
            bool hasMask = alphaMask != null && alphaMask.Length >= tplW * tplH && alphaMask.Any(b => b > 0);
            if (alphaMask != null && !hasMask) return true;
            using (var sMat = Mat.FromPixelData(srcH, srcW, mt, srcData, srcStride))
            using (var tMat = Mat.FromPixelData(tplH, tplW, mt, tplData, tplStride))
            using (var mMat = hasMask ? Mat.FromPixelData(tplH, tplW, MatType.CV_8UC1, alphaMask, tplW) : null)
            using (var res = new Mat())
            {
                if (mMat != null) Cv2.MatchTemplate(sMat, tMat, res, mode, mMat);
                else Cv2.MatchTemplate(sMat, tMat, res, mode);
                Cv2.PatchNaNs(res, methodId == 1 ? 1.0 : 0.0);
                double minV, maxV; Point minL, maxL;
                Cv2.MinMaxLoc(res, out minV, out maxV, out minL, out maxL);
                if (methodId == 1) { maxSim = Math.Max(0.0, Math.Min(1.0, 1.0 - minV)); bestX = minL.X; bestY = minL.Y; }
                else { maxSim = Math.Max(0.0, Math.Min(1.0, maxV)); bestX = maxL.X; bestY = maxL.Y; }
                return true;
            }
        }

        public static bool MatchDeform(
            byte[] srcData, int srcW, int srcH, int srcStride,
            byte[] tplData, int tplW, int tplH, int tplStride,
            string algo, double shrinkDiv, double expandMul, double rotMin, double rotMax,
            out double sim, out int centerX, out int centerY)
        {
            sim = 0.0; centerX = -1; centerY = -1;
            algo = (algo ?? "AKAZE").Trim().ToUpperInvariant();
            if (srcData == null || tplData == null || srcW < 10 || srcH < 10 || tplW < 10 || tplH < 10) return false;

            long tHash = ComputeHash(tplData, tplW, tplH, algo);
            string cacheKey = algo + "_" + tHash;
            CachedFeature tplFeat;
            if (!_tplCache.TryGetValue(cacheKey, out tplFeat))
            {
                using (var tBgr = Mat.FromPixelData(tplH, tplW, MatType.CV_8UC3, tplData, tplStride))
                using (var tGray = new Mat())
                {
                    Cv2.CvtColor(tBgr, tGray, ColorConversionCodes.BGR2GRAY);
                    KeyPoint[] tkp; var tDesc = new Mat();
                    ExtractFeatures(tGray, algo, out tkp, tDesc);
                    if (tkp == null || tkp.Length < 6 || tDesc.Empty()) { tDesc.Dispose(); return false; }
                    tplFeat = new CachedFeature { KeyPoints = tkp, Descriptors = tDesc };
                    if (_tplCache.Count > 32) { foreach (var v in _tplCache.Values) v.Dispose(); _tplCache.Clear(); }
                    _tplCache[cacheKey] = tplFeat;
                }
            }

            KeyPoint[] skp;
            using (var sBgr = Mat.FromPixelData(srcH, srcW, MatType.CV_8UC3, srcData, srcStride))
            using (var sGray = new Mat())
            using (var sDesc = new Mat())
            {
                Cv2.CvtColor(sBgr, sGray, ColorConversionCodes.BGR2GRAY);
                ExtractFeatures(sGray, algo, out skp, sDesc);

                if (skp == null || skp.Length < 6 || sDesc.Empty()) return false;

                using (var matcher = new BFMatcher(NormTypes.Hamming, false))
                {
                    DMatch[][] knn = matcher.KnnMatch(tplFeat.Descriptors, sDesc, 2);
                    var goodMatches = new List<DMatch>();
                    foreach (var pair in knn)
                    {
                        if (pair.Length >= 2 && pair[0].Distance < 0.75f * pair[1].Distance) goodMatches.Add(pair[0]);
                    }
                    if (goodMatches.Count < 6) return false;

                    var objPts = goodMatches.Select(m => tplFeat.KeyPoints[m.QueryIdx].Pt).ToArray();
                    var scnPts = goodMatches.Select(m => skp[m.TrainIdx].Pt).ToArray();

                    using (var inlierMask = new Mat())
                    using (var H = Cv2.FindHomography(InputArray.Create(objPts), InputArray.Create(scnPts), HomographyMethods.Ransac, 4.0, inlierMask))
                    {
                        if (H == null || H.Empty()) return false;
                        int inliers = Cv2.CountNonZero(inlierMask);
                        if (inliers < 6) return false;

                        Point2f[] corners = new[]
                        {
                            new Point2f(0, 0), new Point2f(tplW, 0),
                            new Point2f(tplW, tplH), new Point2f(0, tplH),
                            new Point2f(tplW * 0.5f, tplH * 0.5f)
                        };
                        Point2f[] dstPts = Cv2.PerspectiveTransform(corners, H);

                        double crossSign = 0;
                        for (int i = 0; i < 4; i++)
                        {
                            Point2f a = dstPts[i], b = dstPts[(i + 1) % 4], c = dstPts[(i + 2) % 4];
                            double z = (b.X - a.X) * (c.Y - b.Y) - (b.Y - a.Y) * (c.X - b.X);
                            if (Math.Abs(z) < 1e-3) return false;
                            if (crossSign == 0) crossSign = z;
                            else if ((crossSign > 0) != (z > 0)) return false;
                        }

                        double topLen = Math.Sqrt(Math.Pow(dstPts[1].X - dstPts[0].X, 2) + Math.Pow(dstPts[1].Y - dstPts[0].Y, 2));
                        double leftLen = Math.Sqrt(Math.Pow(dstPts[3].X - dstPts[0].X, 2) + Math.Pow(dstPts[3].Y - dstPts[0].Y, 2));
                        double scaleW = topLen / tplW, scaleH = leftLen / tplH;
                        double minScale = (1.0 / shrinkDiv) * 0.85, maxScale = expandMul * 1.15;
                        if (scaleW < minScale || scaleW > maxScale || scaleH < minScale || scaleH > maxScale) return false;

                        double angleDeg = Math.Atan2(dstPts[1].Y - dstPts[0].Y, dstPts[1].X - dstPts[0].X) * (180.0 / Math.PI);
                        double tolDeg = (rotMin == 0.0 && rotMax == 0.0) ? 3.5 : 2.0;
                        if (angleDeg < rotMin - tolDeg || angleDeg > rotMax + tolDeg) return false;

                        int cx = (int)Math.Round(dstPts[4].X), cy = (int)Math.Round(dstPts[4].Y);
                        if (cx < 0 || cx >= srcW || cy < 0 || cy >= srcH) return false;

                        double ratio = (double)inliers / Math.Min(tplFeat.KeyPoints.Length, 120);
                        double score = Math.Min(1.0, 0.45 + ratio * 0.85 + Math.Min(inliers, 30) * 0.008);
                        sim = Math.Round(score, 3);
                        centerX = cx;
                        centerY = cy;
                        return true;
                    }
                }
            }
        }
    }
}
