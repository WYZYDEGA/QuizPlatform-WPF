using ClosedXML.Excel;
using QuizPlatform.Models;

namespace QuizPlatform.Data
{
    public static class ExportService
    {
        public static void ExportToExcel(string path, List<Attempt> attempts,
                                         Dictionary<int, string> testTitles,
                                         Dictionary<int, string> studentNames)
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Попытки");
            ws.Cell(1, 1).Value = "Студент";
            ws.Cell(1, 2).Value = "Тест";
            ws.Cell(1, 3).Value = "Дата начала";
            ws.Cell(1, 4).Value = "Дата окончания";
            ws.Cell(1, 5).Value = "Баллы";
            ws.Cell(1, 6).Value = "Макс. балл";
            ws.Cell(1, 7).Value = "Процент";
            var hdr = ws.Range(1, 1, 1, 7);
            hdr.Style.Font.Bold = true;
            hdr.Style.Fill.BackgroundColor = XLColor.LightBlue;
            int row = 2;
            foreach (var a in attempts)
            {
                ws.Cell(row, 1).Value = studentNames.GetValueOrDefault(a.StudentId, "?");
                ws.Cell(row, 2).Value = testTitles.GetValueOrDefault(a.TestId, "?");
                ws.Cell(row, 3).Value = a.StartedAt.ToString("yyyy-MM-dd HH:mm");
                ws.Cell(row, 4).Value = a.FinishedAt?.ToString("yyyy-MM-dd HH:mm") ?? "в процессе";
                ws.Cell(row, 5).Value = a.Score;
                ws.Cell(row, 6).Value = a.MaxScore;
                var pct = a.MaxScore > 0 ? a.Score * 100.0 / a.MaxScore : 0;
                ws.Cell(row, 7).Value = pct / 100.0;
                ws.Cell(row, 7).Style.NumberFormat.Format = "0.0%";
                row++;
            }
            ws.Columns().AdjustToContents();

            var ws2 = wb.Worksheets.Add("Статистика");
            ws2.Cell(1, 1).Value = "Показатель";
            ws2.Cell(1, 2).Value = "Значение";
            ws2.Range(1, 1, 1, 2).Style.Font.Bold = true;
            int sr = 2;
            ws2.Cell(sr, 1).Value = "Всего попыток";
            ws2.Cell(sr, 2).Value = attempts.Count; sr++;
            if (attempts.Count > 0 && attempts.Average(a => a.MaxScore) > 0)
            {
                ws2.Cell(sr, 1).Value = "Средний балл";
                ws2.Cell(sr, 2).Value = attempts.Average(a => a.Score * 100.0 / a.MaxScore) / 100.0;
                ws2.Cell(sr, 2).Style.NumberFormat.Format = "0.0%"; sr++;
            }
            sr++;
            ws2.Cell(sr, 1).Value = "Распределение";
            ws2.Cell(sr, 1).Style.Font.Bold = true; sr++;
            ws2.Cell(sr, 1).Value = "Диапазон";
            ws2.Cell(sr, 2).Value = "Кол-во";
            ws2.Cell(sr, 1).Style.Font.Bold = true;
            ws2.Cell(sr, 2).Style.Font.Bold = true; sr++;
            var ranges = new[] { "0-20%", "21-40%", "41-60%", "61-80%", "81-100%" };
            var bounds = new[] { 20, 40, 60, 80, 100 };
            for (int i = 0; i < ranges.Length; i++)
            {
                int lo = i == 0 ? 0 : bounds[i - 1] + 1;
                int hi = bounds[i];
                int cnt = attempts.Count(a => a.MaxScore > 0
                    && a.Score * 100.0 / a.MaxScore >= lo
                    && a.Score * 100.0 / a.MaxScore <= hi);
                ws2.Cell(sr, 1).Value = ranges[i];
                ws2.Cell(sr, 2).Value = cnt;
                sr++;
            }
            ws2.Columns().AdjustToContents();

            wb.SaveAs(path);
        }
    }
}