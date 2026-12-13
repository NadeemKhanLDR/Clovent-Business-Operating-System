using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.MasterData;
using DevExpress.XtraEditors.Controls;

namespace Clovent.Desktop.Forms.Identity.Users;

/// <summary>
/// Create/edit dialog for a User. Email and Username are only editable when
/// creating - <c>User</c>'s domain surface has no rename-email/rename-username
/// mutator (only <c>ChangeDisplayName</c>), so an existing user's identity
/// fields are shown read-only rather than silently discarding an edit the
/// domain can't apply. Company/Branch/Role assignment is offered here too,
/// even though each is its own command server-side - the caller
/// (<see cref="UsersForm"/>) sends whichever of
/// <c>AssignUserCompanyCommand</c>/<c>AssignUserBranchCommand</c>/
/// <c>AssignUserToRoleCommand</c>/<c>RemoveUserFromRoleCommand</c> changed
/// after this dialog closes, one edit surface instead of four. Control tree
/// (fields, <c>AddField</c> calls, dialog sizing) lives in
/// <c>UserEditForm.Designer.cs</c>; this file holds behavior only.
/// </summary>
public sealed partial class UserEditForm : MasterDataEditFormBase
{
    private readonly Dictionary<string, Guid> _companiesByDisplay = [];
    private readonly Dictionary<string, Guid> _branchesByDisplay = [];
    private readonly Dictionary<string, Guid> _rolesByDisplay = [];

    /// <summary>Design-time-only constructor for the Visual Studio WinForms Designer - never used at runtime.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    [Obsolete("Designer only", true)]
    public UserEditForm() : base("Edit User")
    {
        InitializeComponent();
        }

    /// <summary>
    /// Builds the dialog. <paramref name="title"/> is the dialog's caption.
    /// Pass <paramref name="isNew"/> <see langword="false"/> to lock
    /// Email/Username for an existing user, since <c>User</c> exposes no
    /// rename-email/rename-username mutator. <paramref name="email"/>,
    /// <paramref name="userName"/>, and <paramref name="displayName"/>
    /// pre-populate the fields.
    /// </summary>
    public UserEditForm(string title, bool isNew, string? email = null, string? userName = null, string? displayName = null) : base(title)
    {
        InitializeComponent();
        if (Clovent.Desktop.Forms.Base.DesignModeHelper.IsInDesignMode)
            return;

        foreach (var combo in new[] { _companyCombo, _branchCombo })
        {
            if (combo.Properties.Buttons.Count == 0)
                combo.Properties.Buttons.Add(new EditorButton(ButtonPredefines.Combo));
        }

        _emailEdit.Text = email ?? string.Empty;
        _emailEdit.Enabled = isNew;
        _userNameEdit.Text = userName ?? string.Empty;
        _userNameEdit.Enabled = isNew;
        _displayNameEdit.Text = displayName ?? string.Empty;
        _isNew = isNew;
        _newPinEdit.Properties.NullValuePrompt = isNew ? "Optional" : "Leave blank to keep current PIN";
        _clearPin.CheckedChanged += (_, _) =>
        {
            _newPinEdit.Enabled = _confirmPinEdit.Enabled = _visibilityButton.Enabled = !_clearPin.Checked;
            if (_clearPin.Checked)
            {
                _newPinEdit.Text = _confirmPinEdit.Text = string.Empty;
                SetPinVisibility(false);
            }
        };
        ConfigureAccess("PendingActivation", false, false, false);
        using var eye = new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" width="24" height="24"><g fill="none" stroke="#3476A8" stroke-width="2"><path d="M2 12 Q12 -2 22 12 Q12 26 2 12 Z"/><circle cx="12" cy="12" r="3"/></g></svg>"""));
        _visibilityButton.ImageOptions.SvgImage = DevExpress.Utils.Svg.SvgImage.FromStream(eye);
        _visibilityButton.ImageOptions.SvgImageSize = new Size(16, 16);
        _visibilityButton.Click += (_, _) => SetPinVisibility(_newPinEdit.Properties.PasswordChar != '\0');
    }

    private readonly bool _isNew;
    private bool _wasActive;
    internal bool? ActiveChange => _active.Enabled && _active.Checked != _wasActive ? _active.Checked : null;
    internal bool ClearPin => _clearPin.Enabled && _clearPin.Checked;
    internal string NewPin => _newPinEdit.Enabled ? _newPinEdit.Text.Trim() : string.Empty;

    internal void ConfigureAccess(string status, bool canSetPin, bool canActivate, bool canDeactivate)
    {
        _wasActive = status == "Active";
        _active.Checked = _wasActive;
        _active.Enabled = status switch
        {
            "Active" => canDeactivate,
            "PendingActivation" or "Inactive" => canActivate,
            _ => false
        };
        _clearPin.Visible = _clearPin.Enabled = !_isNew && canSetPin;
        _newPinEdit.Enabled = _confirmPinEdit.Enabled = _visibilityButton.Enabled = canSetPin;
    }

    private void SetPinVisibility(bool show)
    {
        _newPinEdit.Properties.PasswordChar = _confirmPinEdit.Properties.PasswordChar = show ? '\0' : '*';
        _visibilityButton.Text = show ? "Hide both PINs" : "Show both PINs";
    }

    /// <inheritdoc/>
    // Measure before the base Load handler calculates the dialog's minimum size.
    protected override void OnLoad(EventArgs e)
    {
        ApplyUserLayout();
        ClientSize = new Size(DesktopDpi.Scale(440, this), DesktopDpi.Scale(320, this));
        base.OnLoad(e);

        // Dock the footer before the fill panel so the roles list stops above the buttons.
        _contentPanel.BringToFront();
        var available = Screen.FromControl(this).WorkingArea.Height;
        if (Height > available)
        {
            _contentPanel.AutoSize = false;
            _contentPanel.AutoScroll = true;
            MinimumSize = new Size(MinimumSize.Width, available);
            Height = available;
        }
    }

    /// <inheritdoc/>
    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        ApplyUserLayout();
    }

    private void ApplyUserLayout()
    {
        int ScalePx(int value) => DesktopDpi.Scale(value, this);
        var gap = ScalePx(5);
        var editors = new DevExpress.XtraEditors.TextEdit[]
        {
            _emailEdit, _userNameEdit, _displayNameEdit, _companyCombo, _branchCombo, _newPinEdit, _confirmPinEdit
        };

        _contentPanel.SuspendLayout();
        try
        {
            _contentPanel.Padding = new Padding(ScalePx(16), ScalePx(8), ScalePx(16), gap);
            foreach (var editor in editors)
            {
                var row = _contentPanel.GetRow(editor);
                var label = _contentPanel.GetControlFromPosition(0, row)!;
                label.Padding = Padding.Empty;
                label.Margin = new Padding(0, 0, ScalePx(12), 0);
                editor.Margin = new Padding(0, gap, 0, gap);
                editor.Properties.AutoHeight = false;
                editor.Dock = DockStyle.Fill;

                var height = Math.Max(ScalePx(32), Math.Max(editor.PreferredSize.Height, label.PreferredSize.Height));
                _contentPanel.RowStyles[row] = new RowStyle(SizeType.Absolute, height + editor.Margin.Vertical);
            }

            label6.Dock = DockStyle.None;
            label6.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            label6.Padding = Padding.Empty;
            label6.Margin = new Padding(0, ScalePx(10), ScalePx(12), 0);
            _rolesList.Margin = new Padding(0, gap, 0, 0);
            SetFixedRowHeight(_rolesList, 92);
            DialogButtonPanel.Padding = new Padding(ScalePx(16), gap, ScalePx(16), ScalePx(12));
            DialogCancelButton.Margin = new Padding(ScalePx(8), 0, 0, 0);
        }
        finally
        {
            _contentPanel.ResumeLayout(true);
        }
    }

    /// <summary>The entered email address.</summary>
    public string EmailValue => _emailEdit.Text.Trim();

    /// <summary>The entered login handle.</summary>
    public string UserNameValue => _userNameEdit.Text.Trim();

    /// <summary>The entered display name.</summary>
    public string DisplayNameValue => _displayNameEdit.Text.Trim();

    /// <summary>The selected company id, or <see langword="null"/> if none selected.</summary>
    public Guid? SelectedCompanyId => _companyCombo.SelectedItem is string display && _companiesByDisplay.TryGetValue(display, out var id) ? id : null;

    /// <summary>The selected branch id, or <see langword="null"/> if none selected.</summary>
    public Guid? SelectedBranchId => _branchCombo.SelectedItem is string display && _branchesByDisplay.TryGetValue(display, out var id) ? id : null;

    /// <summary>
    /// The set of role ids currently checked. Enumerates
    /// <c>CheckedListBoxItem.Value</c> rather than the items themselves -
    /// see <see cref="Roles.RoleEditForm.SelectedPermissionIds"/>'s doc
    /// comment for why <c>.OfType&lt;string&gt;()</c> directly on
    /// <c>CheckedItems</c> silently matches nothing (the identical bug
    /// existed here too: a user's role assignment never actually saved).
    /// </summary>
    public IReadOnlyCollection<Guid> SelectedRoleIds =>
        [.. _rolesList.CheckedItems.OfType<CheckedListBoxItem>()
            .Select(item => item.Value as string)
            .Where(display => display is not null && _rolesByDisplay.ContainsKey(display))
            .Select(display => _rolesByDisplay[display!])];

    /// <summary>Populates the Company combo. Call before showing the dialog.</summary>
    public void LoadCompanies(IReadOnlyList<(Guid Id, string Name)> companies, Guid? selected)
    {
        _companiesByDisplay.Clear();
        _companyCombo.Properties.Items.Clear();
        _companyCombo.Properties.Items.Add(string.Empty);
        foreach (var (id, name) in companies)
        {
            _companiesByDisplay[name] = id;
            _companyCombo.Properties.Items.Add(name);
        }

        _companyCombo.SelectedItem = selected is { } id2 && companies.FirstOrDefault(c => c.Id == id2) is { Name: var name2 } && name2 is not null
            ? name2
            : string.Empty;
    }

    /// <summary>Populates the Branch combo. Call before showing the dialog.</summary>
    public void LoadBranches(IReadOnlyList<(Guid Id, string Name)> branches, Guid? selected)
    {
        _branchesByDisplay.Clear();
        _branchCombo.Properties.Items.Clear();
        _branchCombo.Properties.Items.Add(string.Empty);
        foreach (var (id, name) in branches)
        {
            _branchesByDisplay[name] = id;
            _branchCombo.Properties.Items.Add(name);
        }

        _branchCombo.SelectedItem = selected is { } id2 && branches.FirstOrDefault(b => b.Id == id2) is { Name: var name2 } && name2 is not null
            ? name2
            : string.Empty;
    }

    /// <summary>Populates the Roles checklist. Call before showing the dialog.</summary>
    public void LoadRoles(IReadOnlyList<(Guid Id, string Name)> roles, IReadOnlyCollection<Guid> assigned)
    {
        _rolesByDisplay.Clear();
        _rolesList.Items.Clear();
        foreach (var (id, name) in roles)
        {
            _rolesByDisplay[name] = id;
            _rolesList.Items.Add(name, assigned.Contains(id));
        }
    }

    /// <inheritdoc/>
    protected override bool ValidateFields(out string error)
    {
        if (string.IsNullOrWhiteSpace(_emailEdit.Text))
        {
            error = "Email is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(_userNameEdit.Text))
        {
            error = "Username is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(_displayNameEdit.Text))
        {
            error = "Display Name is required.";
            return false;
        }

        if (NewPin != _confirmPinEdit.Text.Trim())
        {
            error = "New PIN and confirmation do not match.";
            return false;
        }

        if (NewPin.Length > 0)
        {
            var result = Clovent.Authentication.Pins.PinPolicy.Default.Evaluate(NewPin);
            if (!result.IsSatisfied)
            {
                error = Clovent.Authentication.AuthenticationDomainException.PinPolicyViolated(result.Violations).Message;
                return false;
            }
        }

        error = string.Empty;
        return true;
    }

    }
