namespace Shiosai
{
    // Read the numbers from the same sources as the station boards. Direction
    // follows the line's stop order. A sign can point beyond the playable line
    // (Shinjuku track 4), so check Neighbour separately for actual departures.
    public static class InterchangeTrack
    {
        public static int Number(TokyoLine line,int stop,int direction)
        {
            if(line?.Network==null || stop<0 || stop>=line.Count || direction is not (1 or -1))return 0;
            var station=line.Stops[stop];
            if(KandaWalk.Available(line,station))return KandaWalk.Number(line.Code,direction);
            var layout=TokyoLayout.At(line,station);
            return direction>0?layout.Forward:layout.Reverse;
        }
    }
}
