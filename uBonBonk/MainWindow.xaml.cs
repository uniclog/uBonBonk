using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace uBonBonk;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{ 
    // анимки
    private bool isHitting = false;
    private readonly BitmapImage idleImage;
    private readonly BitmapImage hitImage;
    private DispatcherTimer hitTimer;
    
    // хуки клавиатуры
    private const int WH_KEYBOARD_LL = 13;
    private const int WH_MOUSE_LL = 14;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_RBUTTONDOWN = 0x0204;
    
    private delegate IntPtr LowLevelProc(int nCode, IntPtr wParam, IntPtr lParam);
    private LowLevelProc keyboardProc;
    private LowLevelProc mouseProc;
    
    private static IntPtr keyboardHookID = IntPtr.Zero;
    private static IntPtr mouseHookID = IntPtr.Zero;
     
    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);
     
    
    public MainWindow()
    {
        InitializeComponent();
        
        
        hitTimer = new DispatcherTimer();
        hitTimer.Interval = TimeSpan.FromMilliseconds(100); 
        hitTimer.Tick += HitTimer_Tick;
        
        try
        {
            idleImage = new BitmapImage(new Uri("pack://application:,,,/Resources/cat_idle.png"));
            hitImage = new BitmapImage(new Uri("pack://application:,,,/Resources/cat_hit.png"));
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка загрузки изображений: {ex.Message}\nУбедитесь, что файлы .png находятся в папке Images и их Build Action = Resource.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            this.Close();
            return;
        }
        
        UBonBonkCatImage.Source = idleImage;

        // Инициализация и установка хуков
        keyboardProc = KeyboardHookCallback;
        mouseProc = MouseHookCallback;
        SetHooks();
            
        // Обеспечиваем, что хуки будут сняты при закрытии
        this.Closing += MainWindow_Closing;
    }
    
    private void SetHooks()
    {
        using (var curModule = System.Diagnostics.Process.GetCurrentProcess().MainModule)
        {
            IntPtr moduleHandle = GetModuleHandle(curModule.ModuleName);
            keyboardHookID = SetWindowsHookEx(WH_KEYBOARD_LL, keyboardProc, moduleHandle, 0);
            mouseHookID = SetWindowsHookEx(WH_MOUSE_LL, mouseProc, moduleHandle, 0);
        }
    }
    
    private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == (IntPtr)WM_KEYDOWN)
        {
            // WPF требует, чтобы обновления UI происходили в основном потоке (Dispatcher)
            Dispatcher.Invoke(HandleKeyPress, DispatcherPriority.Normal);
        }
        return CallNextHookEx(keyboardHookID, nCode, wParam, lParam);
    }
    
    private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (wParam == (IntPtr)WM_LBUTTONDOWN || wParam == (IntPtr)WM_RBUTTONDOWN))
        {
            // WPF требует, чтобы обновления UI происходили в основном потоке (Dispatcher)
            Dispatcher.Invoke(HandleKeyPress, DispatcherPriority.Normal);
        }
        return CallNextHookEx(mouseHookID, nCode, wParam, lParam);
    }
    
    private void HandleKeyPress()
    {
        if (isHitting)
            return;

        isHitting = true;
            
        UBonBonkCatImage.Source = hitImage;
        hitTimer.Start();
    }
    
    private void HitTimer_Tick(object sender, EventArgs e)
    {
        hitTimer.Stop();
        UBonBonkCatImage.Source = idleImage;
        isHitting = false;
    }
    
    private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        if (keyboardHookID != IntPtr.Zero)
            UnhookWindowsHookEx(keyboardHookID);
            
        if (mouseHookID != IntPtr.Zero)
            UnhookWindowsHookEx(mouseHookID);
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        this.DragMove();
    }
}