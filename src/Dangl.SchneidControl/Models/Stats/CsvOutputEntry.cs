using CsvHelper;

namespace Dangl.SchneidControl.Models.Stats
{
    [CsvRecord]
    public partial class CsvOutputEntry
    {
        [CsvColumn("Datum", Index = 0)]
        public DateTime DateUtc { get; set; }

        [CsvColumn("Wert", Index = 1)]
        public decimal Value { get; set; }
    }
}
