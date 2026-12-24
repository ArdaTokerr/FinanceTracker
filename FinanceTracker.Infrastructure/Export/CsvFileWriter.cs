using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using FinanceTracker.Application.Common.Interfaces;

namespace FinanceTracker.Infrastructure.Export;

public class CsvFileWriter : ICsvWriter
{
    // tr-TR: ayraç ";" ve ondalık "," olur, Türkçe Excel'de sütunlar doğru ayrılır
    private static readonly CsvConfiguration Config = new(new CultureInfo("tr-TR"));

    public byte[] Write<T>(IEnumerable<T> records)
    {
        using var stream = new MemoryStream();

        // true = UTF-8 BOM yaz → Excel Türkçe karakterleri doğru gösterir
        using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)))
        using (var csv = new CsvWriter(writer, Config))
        {
            csv.WriteRecords(records);
        }

        return stream.ToArray();
    }
}