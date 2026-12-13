namespace VisionMachine.UI.Services
{
    /// <summary>Hop thoai cua WPF, tach ra de ViewModel khong goi MessageBox truc tiep.</summary>
    public interface IDialogService
    {
        void ShowInfo(string title, string message);
        bool Confirm(string title, string message);

        /// <summary>Hoi noi luu roi ghi noi dung; tra ve false neu nguoi dung huy.</summary>
        bool SaveTextFile(string filter, string defaultFileName, string content);

        /// <summary>Mo thu muc bang Explorer; tra ve false neu thu muc khong ton tai.</summary>
        bool OpenFolder(string path);
    }
}
