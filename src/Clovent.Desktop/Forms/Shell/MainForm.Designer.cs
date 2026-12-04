using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Docking2010;
using DevExpress.XtraBars.Docking2010.Views;
using DevExpress.XtraBars.Docking2010.Views.Tabbed;
using DevExpress.XtraBars.Ribbon;

namespace Clovent.Desktop.Forms.Shell;

partial class MainForm
{
    private IContainer components = null!;
    private RibbonControl _ribbon = null!;
    private RibbonStatusBar _statusBar = null!;
    private DocumentManager _documentManager = null!;
    private TabbedView _tabbedView = null!;
    private BarStaticItem _userStatusItem = null!;
    private BarStaticItem _attendanceStatusItem = null!;
    private BarStaticItem _statusLabel = null!;

    private void InitializeComponent()
    {
        components = new Container();
        _ribbon = new RibbonControl();
        _statusBar = new RibbonStatusBar();
        _documentManager = new DocumentManager(components);
        _tabbedView = new TabbedView(components);
        _userStatusItem = new BarStaticItem();
        _attendanceStatusItem = new BarStaticItem();
        _statusLabel = new BarStaticItem();
        ((ISupportInitialize)_ribbon).BeginInit();
        ((ISupportInitialize)_documentManager).BeginInit();
        ((ISupportInitialize)_tabbedView).BeginInit();
        SuspendLayout();
        //
        // _userStatusItem
        //
        _userStatusItem.Caption = "Not signed in";
        _userStatusItem.Id = 1;
        _userStatusItem.Name = "_userStatusItem";
        //
        // _attendanceStatusItem
        //
        _attendanceStatusItem.Caption = "○ Not Punched In";
        _attendanceStatusItem.Id = 2;
        _attendanceStatusItem.Name = "_attendanceStatusItem";
        //
        // _statusLabel
        //
        _statusLabel.Caption = "Ready";
        _statusLabel.Id = 3;
        _statusLabel.Name = "_statusLabel";
        //
        // _ribbon
        //
        _ribbon.ApplicationButtonText = "";
        _ribbon.Dock = DockStyle.Top;
        _ribbon.Items.AddRange(new BarItem[] { _userStatusItem, _attendanceStatusItem, _statusLabel });
        _ribbon.MaxItemId = 4;
        _ribbon.Name = "_ribbon";
        _ribbon.ShowApplicationButton = DefaultBoolean.False;
        //
        // _statusBar
        //
        _statusBar.Dock = DockStyle.Bottom;
        _statusBar.Ribbon = _ribbon;
        _statusBar.ItemLinks.Add(_userStatusItem);
        _statusBar.ItemLinks.Add(_attendanceStatusItem);
        _statusBar.ItemLinks.Add(_statusLabel);
        _statusBar.Name = "_statusBar";
        //
        // _documentManager
        //
        _documentManager.ContainerControl = this;
        _documentManager.MenuManager = _ribbon;
        _documentManager.View = _tabbedView;
        _documentManager.ViewCollection.AddRange(new BaseView[] { _tabbedView });
        //
        // MainForm
        //
        MinimumSize = new Size(1024, 640);
        Name = "MainForm";
        Size = new Size(1366, 800);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Clovent Business Operating System";
        Controls.Add(_statusBar);
        Controls.Add(_ribbon);
        Ribbon = _ribbon;
        StatusBar = _statusBar;
        ((ISupportInitialize)_ribbon).EndInit();
        ((ISupportInitialize)_documentManager).EndInit();
        ((ISupportInitialize)_tabbedView).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }
}
