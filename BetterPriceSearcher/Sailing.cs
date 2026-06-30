namespace BetterPriceSearcher;

public class Sailing
{
    public string Ship { get; set; } = default!;
    public DateTime DepartureDate { get; set; }
    public int Nights { get; set; }
    public string DepartingPort { get; set; } = default!;
    public int InsidePrice { get; set; } = 0;
    public int InsidePriceDiscount { get; set; } = 0;
    public int OceanPrice { get; set; } = 0;
    public int OceanPriceDiscount { get; set; } = 0;
    public int BalconyPrice { get; set; } = 0;
    public int BalconyPriceDiscount { get; set; } = 0;
    public int SuitePrice { get; set; } = 0;
    public int SuitePriceDiscount { get; set; } = 0;
    public string Itinerary { get; set; } = default!;

    override public string ToString() =>
        //Wonder of the Seas | Sun, Aug 25th 2024 | 7 | Port Canaveral | $1,109 | $1,263 $1,091 (172)  | $1,331 | $2,374 | Cozumel, Roatan, Puerto Costa Maya, Mexico | 
        //$"{Ship} | {DepartureDate:MM/dd/yy} | {Nights} | {DepartingPort} | {InsidePrice:N0} | ({InsidePriceDiscount}) | {OceanPrice:N0} | ({OceanPriceDiscount}) | {BalconyPrice:N0} | ({BalconyPriceDiscount}) | {SuitePrice:N0} | ({SuitePriceDiscount}) | {Itinerary}";
        $"{Ship} | {DepartureDate:MM/dd/yy} | {DepartureDate:ddd} | {Nights} | {DepartingPort} | {InsidePrice:N0} | {OceanPrice:N0} | {BalconyPrice:N0} | {SuitePrice:N0} | {Itinerary}";
}
