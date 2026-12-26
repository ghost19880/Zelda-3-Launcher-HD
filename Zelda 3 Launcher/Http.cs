namespace Zelda_3_Launcher
{
    // The downloads of the launcher: one client and one way to fetch a file
    internal static class Http
    {
        // How long a download may stay without receiving anything
        private static readonly TimeSpan kStall = TimeSpan.FromSeconds(30);

        public static HttpClient NewClient(TimeSpan timeout)
        {
            var client = new HttpClient { Timeout = timeout };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Zelda-3-Launcher");
            return client;
        }

        // Downloads a file, telling the progress in thousandths. It is written
        // aside and takes the name of destination only when it is complete: a
        // broken download throws and leaves what was there before
        public static async Task DownloadAsync(string url, string destination, Action<int> progress)
        {
            using var client = NewClient(kStall);
            using var stall = new CancellationTokenSource(kStall);
            using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, stall.Token);
            response.EnsureSuccessStatusCode();
            long total = response.Content.Headers.ContentLength ?? 0, done = 0;

            var part = destination + ".part";
            try
            {
                using (var input = await response.Content.ReadAsStreamAsync(stall.Token))
                using (var output = File.Create(part))
                {
                    var buffer = new byte[81920];
                    while (true)
                    {
                        stall.CancelAfter(kStall);
                        int n = await input.ReadAsync(buffer, stall.Token);
                        if (n == 0) break;
                        await output.WriteAsync(buffer.AsMemory(0, n));
                        done += n;
                        if (total > 0) progress((int)Math.Min(done * 1000 / total, 1000));
                    }
                }
                File.Move(part, destination, true);
            }
            catch
            {
                try { File.Delete(part); } catch { }
                throw;
            }
        }
    }
}
