using System;
using System.Collections.Generic;


//Decides HOW a print is split into batches, when it is too big to be printed in one go.
//( PrintManager decides WHICH PRINTER gets which print. )
//
//Everything is counted in SHEETS ( copies and double sided printing included ), because that is what
//fills a printer's tray.
//
//SheetLimit is the most sheets one batch may use, INCLUDING its header sheet. So the content of a batch
//can use at most ( SheetLimit - 1 ) sheets.
//
//The rules ( C = copies, S = sheets of ONE copy, Cap = SheetLimit - 1 ) =
//
//0. S x C <= Cap                                -> one batch, nothing to split.
//
//1. C > 1, S <= Cap, and ( collated, or the pages can't be cut )
//                                               -> batches of WHOLE COPIES. e.g. 3 copies of 35 sheets
//                                                  = batch 1 : copies 1-2, batch 2 : copy 3.
//                                                  Every copy stays together, no page is cut.
//
//2. The pages can't be cut ( odd / even pages, more than 1 page per sheet ), and rule 1 doesn't apply
//                                               -> one batch which is too big ( nothing else is possible ).
//
//3. Collated, or 1 copy, or too many copies     -> every copy is cut into page ranges, and the copies are
//                                                  printed one after another ( copy 1 fully, then copy 2 ... ).
//
//4. Uncollated ( C > 1 )                        -> page ranges, and each range is printed with ALL its copies
//                                                  ( 1 1 1, 2 2 2 ... which is what uncollated means anyway ).
//
//The number of batches is always the smallest possible, and they are made as equal in size as possible.
//In double sided printing a page range always starts on the front of a sheet ( an even number of pages ),
//except for the last range.
public static class PrintPlanner
{
    //One batch of one print.
    public class PlannedBatch
    {
        public int BatchNumber;     // 1-based
        public int PageStart;       // 1-based, inclusive
        public int PageEnd;         // 1-based, inclusive
        public int CopyFrom;        // 1-based, inclusive
        public int CopyTo;          // 1-based, inclusive
        public int Copies;
        public int Sheets;          // copies included, header NOT included
    }





    //Sheets of ONE copy of this print.
    public static int SheetsPerCopy(PrintDetails Print)
    {
        if (Print.EffectiveSheets > 0)
        {
            return Print.EffectiveSheets;
        }

        int Pages = Math.Max(1, Print.Pages);

        return Print.SideSelection == SideSelectionEnum.DoubleSided ? (Pages + 1) / 2 : Pages;
    }

    //True if the pages of this print can be cut into ranges. Odd / even pages, and more than 1 page per sheet, change
    //which pages / sheets are printed, so the simple page maths below wouldn't be right for them.
    public static bool CanCutPages(PrintDetails Print)
    {
        return Print.PageSelection == PageSelectionEnum.AllPages
            && Print.PagesPerSheet == PagesPerSheetEnum._1;
    }





    public static List<PlannedBatch> PlanBatches(PrintDetails Print, int SheetLimit)
    {
        List<PlannedBatch> Result = new List<PlannedBatch>();

        int Copies = Math.Max(1, Print.Copies);
        int Pages = Math.Max(1, Print.Pages);

        bool Duplex = Print.SideSelection == SideSelectionEnum.DoubleSided;
        bool Collated = Print.CollatedOrNot == CollatedOrNotEnum.Collated;
        bool CanCut = CanCutPages(Print);

        int PerCopy = SheetsPerCopy(Print);

        //One sheet of every batch is its header.
        int Cap = Math.Max(1, SheetLimit - 1);



        //----- Rule 0 : it fits -----

        if (PerCopy * Copies <= Cap)
        {
            Result.Add(Make(1, 1, Pages, 1, Copies, PerCopy * Copies));

            return Result;
        }



        //----- Rule 1 : whole copies per batch -----

        if (Copies > 1 && PerCopy <= Cap && (Collated || !CanCut))
        {
            int CopiesPerBatch = Cap / PerCopy;                                 // at least 1

            int BatchCount = (Copies + CopiesPerBatch - 1) / CopiesPerBatch;

            int Base = Copies / BatchCount;
            int Extra = Copies % BatchCount;

            int CopyFrom = 1;

            for (int Index = 0; Index < BatchCount; Index++)
            {
                int CopiesInBatch = Base + (Index < Extra ? 1 : 0);

                Result.Add(Make(Index + 1, 1, Pages, CopyFrom, CopyFrom + CopiesInBatch - 1, PerCopy * CopiesInBatch));

                CopyFrom += CopiesInBatch;
            }

            return Result;
        }



        //----- Rule 2 : too big, but nothing can be split -----

        if (!CanCut)
        {
            Result.Add(Make(1, 1, Pages, 1, Copies, PerCopy * Copies));

            return Result;
        }



        //----- Rules 3 and 4 : page ranges -----

        if (Collated || Copies == 1 || Cap < Copies)
        {
            List<int[]> Ranges = SplitPages(Pages, Duplex, Cap);

            int Number = 1;

            for (int Copy = 1; Copy <= Copies; Copy++)
            {
                foreach (int[] Range in Ranges)
                {
                    Result.Add(Make(Number, Range[0], Range[1], Copy, Copy, Range[2]));

                    Number++;
                }
            }
        }
        else
        {
            List<int[]> Ranges = SplitPages(Pages, Duplex, Cap / Copies);

            int Number = 1;

            foreach (int[] Range in Ranges)
            {
                Result.Add(Make(Number, Range[0], Range[1], 1, Copies, Range[2] * Copies));

                Number++;
            }
        }

        return Result;
    }





    //Cuts Pages pages into the FEWEST ranges which use at most MaxSheets sheets each, as equal as possible.
    //Returns { PageStart, PageEnd, Sheets } for each range.
    private static List<int[]> SplitPages(int Pages, bool Duplex, int MaxSheets)
    {
        MaxSheets = Math.Max(1, MaxSheets);

        int TotalSheets = Duplex ? (Pages + 1) / 2 : Pages;

        int RangeCount = (TotalSheets + MaxSheets - 1) / MaxSheets;

        int Base = TotalSheets / RangeCount;
        int Extra = TotalSheets % RangeCount;

        List<int[]> Ranges = new List<int[]>();

        int Start = 1;

        for (int Index = 0; Index < RangeCount; Index++)
        {
            int SheetsInRange = Base + (Index < Extra ? 1 : 0);

            int PagesInRange = SheetsInRange * (Duplex ? 2 : 1);

            int End = Math.Min(Pages, Start + PagesInRange - 1);

            int Sheets = Duplex ? (End - Start + 2) / 2 : (End - Start + 1);

            Ranges.Add(new int[] { Start, End, Sheets });

            Start = End + 1;
        }

        return Ranges;
    }

    private static PlannedBatch Make(int Number, int PageStart, int PageEnd, int CopyFrom, int CopyTo, int Sheets)
    {
        PlannedBatch Batch = new PlannedBatch();

        Batch.BatchNumber = Number;
        Batch.PageStart = PageStart;
        Batch.PageEnd = PageEnd;
        Batch.CopyFrom = CopyFrom;
        Batch.CopyTo = CopyTo;
        Batch.Copies = CopyTo - CopyFrom + 1;
        Batch.Sheets = Sheets;

        return Batch;
    }
}