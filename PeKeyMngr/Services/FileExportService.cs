using System.Diagnostics;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PeKeyMngr.Data;

namespace PeKeyMngr.Services
{
    public class FileExportService(
        IServiceScopeFactory factory,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger<FileExportService> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                DateTime today = DateTime.Today;
                await TryExportAsync(today.AddDays(-1), false, cancellationToken);
                await TryExportAsync(new DateTime(today.Year, today.Month, 1).AddMonths(-1), true, cancellationToken);
                await Task.Delay(TimeSpan.FromHours(1), cancellationToken);
            }
        }

        private async Task TryExportAsync(DateTime date, bool monthly, CancellationToken cancellationToken)
        {
            try
            {
                using IServiceScope scope = factory.CreateScope();
                ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                string directory = configuration["Reports:Directory"] ?? Path.Combine(environment.ContentRootPath, "Reports");
                string typst = configuration["Reports:TypstPath"] ?? "typst";
                string name = monthly ? $"monthly-{date:yyyy-MM}" : $"daily-{date:yyyy-MM-dd}";
                if (!File.Exists(Path.Combine(directory, name + ".pdf")))
                {
                    await GenerateReportAsync(context, date, monthly, directory, typst, cancellationToken);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to export {Period} report for {Date}", monthly ? "monthly" : "daily", date);
            }
        }

        public static Task<string> GenerateDailyReportAsync(ApplicationDbContext context, DateTime date, string directory,
            string typstPath = "typst", CancellationToken cancellationToken = default) =>
            GenerateReportAsync(context, date, false, directory, typstPath, cancellationToken);

        public static Task<string> GenerateMonthlyReportAsync(ApplicationDbContext context, DateTime date, string directory,
            string typstPath = "typst", CancellationToken cancellationToken = default) =>
            GenerateReportAsync(context, date, true, directory, typstPath, cancellationToken);

        private static async Task<string> GenerateReportAsync(ApplicationDbContext context, DateTime date, bool monthly,
            string directory, string typstPath, CancellationToken cancellationToken)
        {
            DateTime start = monthly ? new DateTime(date.Year, date.Month, 1) : date.Date;
            DateTime end = monthly ? start.AddMonths(1) : start.AddDays(1);
            string source = await BuildReportSourceAsync(context, start, end, cancellationToken);
            Directory.CreateDirectory(directory);
            string name = monthly ? $"monthly-{start:yyyy-MM}" : $"daily-{start:yyyy-MM-dd}";
            string sourcePath = Path.GetFullPath(Path.Combine(directory, name + ".typ"));
            string pdfPath = Path.GetFullPath(Path.Combine(directory, name + ".pdf"));
            string temporaryPdf = Path.Combine(Path.GetDirectoryName(pdfPath)!, $".{Guid.NewGuid():N}.pdf");
            await File.WriteAllTextAsync(sourcePath, source, cancellationToken);
            try
            {
                ProcessStartInfo info = new(typstPath) { RedirectStandardError = true, UseShellExecute = false };
                info.ArgumentList.Add("compile");
                info.ArgumentList.Add(sourcePath);
                info.ArgumentList.Add(temporaryPdf);
                using Process process = Process.Start(info) ?? throw new InvalidOperationException("Could not start Typst.");
                Task<string> errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
                try
                {
                    await process.WaitForExitAsync(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    if (!process.HasExited)
                    {
                        process.Kill(true);
                    }
                    throw;
                }
                string error = await errorTask;
                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException($"Typst failed: {error}");
                }
                File.Move(temporaryPdf, pdfPath, true);
                return pdfPath;
            }
            finally
            {
                if (File.Exists(temporaryPdf))
                {
                    File.Delete(temporaryPdf);
                }
            }
        }

        public static async Task<string> BuildReportSourceAsync(ApplicationDbContext context, DateTime start, DateTime end,
            CancellationToken cancellationToken = default)
        {
            if (end <= start)
            {
                throw new ArgumentException("The report end must be after its start.", nameof(end));
            }
            var reservations = await context.Reservations.AsNoTracking()
                .Where(r => r.StartTime < end && r.EndTime > start)
                .Select(r => new { r.Room.Building, r.Room.Floor, r.Room.RoomName })
                .ToListAsync(cancellationToken);
            var tickets = await context.IssueTickets.AsNoTracking()
                .Where(t => t.Timestamp >= start && t.Timestamp < end)
                .Select(t => new { t.AffectedRoom.Building, t.AffectedRoom.Floor, t.AffectedRoom.RoomName, t.IssueDescription })
                .ToListAsync(cancellationToken);

            StringBuilder output = new();
            output.AppendLine("""
                #import "@preview/hydra:0.6.3": hydra
                #import "@preview/lilaq:0.6.0" as lq
                #let brandColor = rgb("#FFD3EF")
                #let title = "PeKeyMngr - Statisztika"
                #set text(font: ("Inter", "DejaVu Sans"), size: 12pt, lang: "hu")
                #set page(foreground: align(start, box(fill: brandColor, width: 6%, height: 100%)))
                #align(center + horizon, text(size: 36pt)[#title])
                """);
            output.AppendLine($"#align(bottom)[{start:yyyy.MM.dd} – {end.AddDays(-1):yyyy.MM.dd}]");
            output.AppendLine("""
                #pagebreak()
                #set page(foreground: none)
                #outline()
                #pagebreak()
                #set page(
                  paper: "a4",
                  numbering: "1",
                  header: context {
                    if calc.odd(here().page()) {
                      align(right, emph(hydra(1)))
                    } else {
                      align(left, emph(hydra(2)))
                    }
                    line(length: 100%)
                  },
                  footer: context { align(if calc.odd(here().page()) { right } else { left }, str(here().page())) },
                )
                #set heading(numbering: "1.1")
                #show heading.where(level: 1): it => pagebreak(weak: true) + it
                #show: lq.show_(
                  lq.tick-label.with(kind: "x"),
                  it => box(width: 0pt, align(right, rotate(-45deg, reflow: true, it))),
                )
                #let chart(title, axis, yaxis, threshold, entries) = {
                  let xs = range(entries.len())
                  let xd = entries.map(entry => entry.at(0))
                  let ys = entries.map(entry => entry.at(1))
                  align(center)[#lq.diagram(
                    width: 80%,
                    title: title,
                    xaxis: (ticks: xd.enumerate(), subticks: none, label: text(axis)),
                    yaxis: (label: text(yaxis)),
                    lq.bar(xs, ys, fill: brandColor),
                    ..xs.zip(ys).map(((x, y)) => {
                      let alignment = if y > threshold { top } else { bottom }
                      lq.place(x, y, pad(0.2em)[#y], align: alignment)
                    }),
                  )]
                }
                """);
            output.AppendLine("= Foglaltsági adatok");
            AppendChart(output, "Foglaltsági adatok", "terem neve", "Foglalások száma", 12, "Nincs foglalás.",
                reservations.GroupBy(r => new { r.Building, r.Floor, r.RoomName })
                    .OrderBy(g => g.Key.Building).ThenBy(g => g.Key.Floor).ThenBy(g => g.Key.RoomName)
                    .Select(g => ($"{g.Key.Building} / {g.Key.Floor} / {g.Key.RoomName}", g.Count())));
            output.AppendLine("= Bejelentett hibák száma termek szerint");
            AppendChart(output, "Bejelentett hibák száma termenként", "terem neve", "Hibajegyek száma", 2, "Nincs bejelentett hiba.",
                tickets.GroupBy(t => new { t.Building, t.Floor, t.RoomName })
                    .OrderBy(g => g.Key.Building).ThenBy(g => g.Key.Floor).ThenBy(g => g.Key.RoomName)
                    .Select(g => ($"{g.Key.Building} / {g.Key.Floor} / {g.Key.RoomName}", g.Count())));
            output.AppendLine("= Bejelentett hibák száma egyedi hibák szerint");
            AppendChart(output, "Bejelentett hibák száma egyedi hibák szerint", "hiba megfogalmazása", "Hibajegyek száma", 2, "Nincs bejelentett hiba.",
                tickets.GroupBy(t => t.IssueDescription).OrderBy(g => g.Key).Select(g => (g.Key, g.Count())));
            return output.ToString();
        }

        private static void AppendChart(StringBuilder output, string title, string axis, string yaxis, int threshold, string empty,
            IEnumerable<(string Label, int Count)> entries)
        {
            List<(string Label, int Count)> items = entries.ToList();
            if (items.Count == 0)
            {
                output.AppendLine(empty);
                return;
            }
            output.AppendLine($"#chart({Text(title)}, {Text(axis)}, {Text(yaxis)}, {threshold}, (");
            foreach ((string Label, int Count) item in items)
            {
                output.AppendLine($"  ({Text(item.Label)}, {item.Count}),");
            }
            output.AppendLine("))");
        }

        private static string Text(string value) => "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"")
            .Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t") + "\"";
    }
}