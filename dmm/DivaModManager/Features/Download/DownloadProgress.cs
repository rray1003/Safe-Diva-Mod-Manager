namespace DivaModManager.Features.Download
{
    public class DownloadProgress
    {
        public DownloadProgress(float percentage, long downloadedBytes, long totalBytes, string fileName)
        {
            DownloadedBytes = downloadedBytes;
            TotalBytes = totalBytes;
            Percentage = percentage;
            FileName = fileName;
        }

        public double Speed { get; set; }
        public int Connections { get; set; }
        public bool CanResume { get; set; }
        public string Activity { get; set; }
        public string Summary { get; set; }
        public string Display => (TotalBytes > 0 ? $"{Percentage:P1}   {DownloadedBytes / 1e6:F1} / {TotalBytes / 1e6:F1} MB" :
            $"{DownloadedBytes / 1e6:F1} MB") + $"    {Speed:F2} MB/s    {(Connections<=1?Locale.Pick("單線","Single","単一"):Locale.Pick("分段","Segmented","分割"))}";
        public float Percentage { get; set; }
        public long DownloadedBytes { get; set; }
        public long TotalBytes { get; set; }
        public string FileName { get; set; }
    }
}
