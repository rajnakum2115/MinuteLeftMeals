namespace MinuteLeftMeals.Services
{
    public interface IGeoFilterService
    {
        double CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2);
        bool IsWithinDistance(double lat1, double lon1, double lat2, double lon2, double maxKm);
    }

    public class GeoFilterService : IGeoFilterService
    {
        // Haversine formula
        public double CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2)
        {
            const double EarthRadiusKm = 6371.0;
            double dLat = DegreesToRadians(lat2 - lat1);
            double dLon = DegreesToRadians(lon2 - lon1);
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(DegreesToRadians(lat1)) * Math.Cos(DegreesToRadians(lat2)) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return EarthRadiusKm * c;
        }

        public bool IsWithinDistance(double lat1, double lon1, double lat2, double lon2, double maxKm)
        {
            return CalculateDistanceKm(lat1, lon1, lat2, lon2) <= maxKm;
        }

        private static double DegreesToRadians(double deg) => deg * Math.PI / 180.0;
    }
}


