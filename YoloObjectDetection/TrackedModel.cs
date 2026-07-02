using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Windows.Media.Imaging;

namespace YoloObjectDetection
{
    public class TrackedModel: INotifyPropertyChanged
    {
        private int _index;
        public int Index 
        {

            get => _index;
            set
            {
                _index = value;
                OnPropertyChanged(nameof(Index));
            }
        }


        private string _ID;

        public string ID
        {
            get => _ID;
            set
            {
                _ID = value;
                OnPropertyChanged(nameof(ID));
            }
        }

        private string _similarity; 
        public string Similarity 
        {
            get => _similarity;
            set
            {
                _similarity = value;
                OnPropertyChanged(nameof(Similarity));
            }
        }


        private string _Name;

        public string Name
        { 
            get => _Name    ; 
            set 
            {
                _Name = value; 
                OnPropertyChanged(nameof(Name));
            } 
        }

        private string _position;
        public string Position
        {
            get => _position;
            set
            {
                _position = value;
                OnPropertyChanged(nameof(Position));
            }
        }


        private BitmapImage _imageSource;
        public BitmapImage ImageSource
        {
            get => _imageSource;
            set
            {
                _imageSource = value;
                OnPropertyChanged(nameof(ImageSource));
            }
        }



        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));  
        }
    }
}
