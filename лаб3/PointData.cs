using System.ComponentModel;

namespace лаб3
{
    public class PointData : INotifyPropertyChanged
    {
        private double x;
        private double y;

        public double X
        {
            get => x;
            set { x = value; OnPropertyChanged(nameof(X)); }
        }

        public double Y
        {
            get => y;
            set { y = value; OnPropertyChanged(nameof(Y)); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}