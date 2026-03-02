using System;

namespace SCAT.API
{
    public static class Tools
    {
        public static DateTime ScatTime()
        {
            return DateTime.Now.ToUniversalTime();
        }
    }
}
