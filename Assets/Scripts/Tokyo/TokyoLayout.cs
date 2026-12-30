namespace Shiosai
{
    // Each platform has its own cross-section and two separate stair locations.
    // Dimensions are scene design estimates, in metres, not surveyed measurements.
    public readonly struct TokyoLayout
    {
        public readonly float Width, North, South, Posts, Kiosk;
        public readonly int Forward, Reverse;

        TokyoLayout(float width,float north,float south,float posts,float kiosk,int forward=0,int reverse=0)
        {
            Width=width;North=north;South=south;Posts=posts;Kiosk=kiosk;
            Forward=forward;Reverse=reverse;
        }

        public float Flight(float z) => z<0?North:South;
        public static TokyoLayout At(TokyoLine line,TokyoStop stop)
        {
            if(AkasakaWalk.Available(line,stop))return new(2*(AkasakaWalk.Rail-1.62f),AkasakaWalk.Bottom,AkasakaWalk.Bottom,0,0,AkasakaWalk.Number(line.Code,1),AkasakaWalk.Number(line.Code,-1));
            if(!line.National)
            {
                switch((stop.Name,line.Code))
                {
                    case ("東京","M"): return new(10.2f,34,29,1.51f,13.5f,1,2);
                    case ("新宿","M"): return new(9.6f,25,36,0,-13.5f,1,2);
                    case ("新宿","S"): return new(11.2f,42,27,1.78f,13.5f,5,4);
                    case ("大手町","M"): return new(6.3f,36,36,1.49f,0,1,2);
                    case ("大手町","T"): return new(10.4f,36,76,0,0,3,4);
                    case ("大手町","C"): return new(9.34f,77,77,0,0,5,6);
                    case ("大手町","I"): return new(OtemachiPlan.MitaWidth,57,57,0,0,2,1);
                }
            }
            if(stop.Name=="東京" && line.Code=="JO")return new(10.8f,62,19,1.65f,0,1,4);
            float flight=line.HalfLength*.56f;
            bool hub=stop.Name is "新宿" or "東京";
            return new(stop.SidePlatforms?6.5f:line.Width,flight,flight,hub?1.52f:0,hub?13.5f:0);
        }
    }
}
