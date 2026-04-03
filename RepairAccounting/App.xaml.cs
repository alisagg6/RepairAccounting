using System.Windows;
using RepairAccounting.Models;

namespace RepairAccounting
{
    public partial class App : Application
    {
        public static User CurrentUser { get; set; }
    }
}