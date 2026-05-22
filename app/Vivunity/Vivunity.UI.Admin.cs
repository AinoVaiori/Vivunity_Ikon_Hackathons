public partial class VivunityApp
{
    private readonly ClientReactive<string> _newInviteId = new("");
    private readonly ClientReactive<string> _newInviteNote = new("");

    private void RenderAdminPage(UIView view)
    {
        if (!IsAdmin)
        {
            view.Column(["flex-1 p-8"], content: view =>
            {
                view.Text(["text-xl font-semibold text-[--text-primary]"], "Access denied");
                view.Text(["text-sm text-[--text-tertiary] mt-2"], "Admin privileges required.");
            });
            return;
        }

        view.Column(["flex-1 p-8 max-w-[1000px] mx-auto gap-6 w-full"], content: view =>
        {
            view.Column(["gap-1.5"], content: view =>
            {
                view.Text(["text-3xl font-bold tracking-tight text-[--text-primary] font-heading"], "Admin Panel");
                view.Text(["text-sm text-[--text-tertiary]"],
                    "Manage users, roles, and pre-authorize new admins.");
            });

            RenderStatsSection(view);
            RenderAdminInvitesSection(view);
            RenderUsersSection(view);
        });
    }

    private void RenderAdminInvitesSection(UIView view)
    {
        var pending = _adminInvites.Value.Where(i => i.ConsumedAt == null).ToList();
        var consumed = _adminInvites.Value.Where(i => i.ConsumedAt != null).ToList();

        view.Column([
            "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-6 gap-4 shadow-sm"
        ], content: view =>
        {
            view.Row(["items-center gap-2"], content: v =>
            {
                v.Icon(["w-4 h-4 text-[--text-brand-secondary]"], name: "shield-plus");
                v.Text(["text-base font-semibold text-[--text-primary]"], "Pre-authorize new admins");
            });

            view.Text(["text-xs text-[--text-tertiary] leading-relaxed"],
                "Add an email or user identifier. When a user joins matching that identifier (their user ID or display name), they'll be automatically promoted to Admin on first login. One-time consumption.");

            view.Row(["gap-2 items-end"], content: view =>
            {
                view.Box(["flex-1 min-w-0"], content: v =>
                    v.Field("Identifier (email / username / user ID)", _newInviteId.Value,
                        "alice@company.com or alice",
                        onValueChange: async x => { _newInviteId.Value = x; }));

                view.Box(["flex-1 min-w-0"], content: v =>
                    v.Field("Note (optional)", _newInviteNote.Value, "Co-organiser",
                        onValueChange: async x => { _newInviteNote.Value = x; }));

                view.Button([Button.PrimaryMd, "shrink-0"], "Add",
                    disabled: string.IsNullOrWhiteSpace(_newInviteId.Value),
                    onClick: async () =>
                    {
                        await SaveAdminInviteAsync(new AdminInvite
                        {
                            Identifier = _newInviteId.Value.Trim(),
                            Note = _newInviteNote.Value,
                            CreatedBy = _currentUserId.Value
                        });
                        _newInviteId.Value = "";
                        _newInviteNote.Value = "";
                        SetStatus("Admin invite added");
                    });
            });

            if (pending.Count > 0)
            {
                view.Column(["gap-2 mt-2"], content: view =>
                {
                    view.Text(["text-[10px] uppercase tracking-wider font-semibold text-[--text-quaternary]"],
                        $"Pending ({pending.Count})");
                    foreach (var inv in pending)
                    {
                        RenderInviteRow(view, inv, consumed: false);
                    }
                });
            }

            if (consumed.Count > 0)
            {
                view.Column(["gap-2 mt-3 pt-3 border-t border-[--border-tertiary]"], content: view =>
                {
                    view.Text(["text-[10px] uppercase tracking-wider font-semibold text-[--text-quaternary]"],
                        $"Already used ({consumed.Count})");
                    foreach (var inv in consumed.Take(5))
                    {
                        RenderInviteRow(view, inv, consumed: true);
                    }
                });
            }
        });
    }

    private void RenderInviteRow(UIView view, AdminInvite inv, bool consumed)
    {
        view.Row([
            "items-center justify-between gap-3 py-2 px-3 rounded-lg",
            consumed
                ? "bg-[--bg-secondary] text-[--text-quaternary]"
                : "bg-[--bg-brand-primary] border border-[--border-brand-secondary]"
        ], content: view =>
        {
            view.Column(["gap-0 flex-1 min-w-0"], content: v =>
            {
                v.Text(["text-sm font-mono text-[--text-primary] truncate"], inv.Identifier);
                if (!string.IsNullOrEmpty(inv.Note))
                {
                    v.Text(["text-[11px] text-[--text-tertiary]"], inv.Note);
                }
                if (consumed && inv.ConsumedAt.HasValue)
                {
                    v.Text(["text-[10px] text-[--text-quaternary]"], $"promoted {inv.ConsumedAt.Value:MMM dd HH:mm}");
                }
            });

            if (!consumed)
            {
                view.Box([
                    "text-xs text-[--text-tertiary] hover:text-[--text-error-primary] cursor-pointer px-2 py-1"
                ], onClick: async () => { await DeleteAdminInviteAsync(inv.Identifier); },
                    content: v => v.Icon(["w-3.5 h-3.5"], name: "x"));
            }
        });
    }

    private void RenderUsersSection(UIView view)
    {
        view.Column([
            "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-6 gap-4 shadow-sm"
        ], content: view =>
        {
            view.Row(["items-center justify-between"], content: view =>
            {
                view.Text(["text-base font-semibold text-[--text-primary]"], "Users");
                view.Text(["text-xs text-[--text-tertiary] tabular-nums"], $"{_users.Value.Count} total");
            });

            view.Column(["gap-1"], content: view =>
            {
                foreach (var user in _users.Value.Values.OrderBy(u => u.DisplayName))
                {
                    var profile = _profiles.Value.GetValueOrDefault(user.Id);
                    var roleStyle = user.Role switch
                    {
                        UserRole.Admin => "bg-[--bg-error-secondary] text-[--text-error-primary] border border-[--border-error-subtle]",
                        UserRole.Organiser => "bg-[--bg-brand-secondary] text-[--text-brand-primary] border border-[--border-brand-secondary]",
                        UserRole.Judge => "bg-[--bg-warning-secondary] text-[--text-warning-primary] border border-[--border-warning-subtle]",
                        _ => "bg-[--bg-muted] text-[--text-tertiary] border border-[--border-secondary]"
                    };

                    view.Row([
                        "items-center justify-between gap-4 py-3 border-b border-[--border-tertiary] last:border-0"
                    ], content: view =>
                    {
                        view.Row(["items-center gap-3 flex-1 min-w-0"], content: view =>
                        {
                            view.Box([
                                "w-9 h-9 rounded-full flex items-center justify-center text-xs font-bold text-white shrink-0",
                                "bg-gradient-to-br from-[--brand-400] to-[--brand-600]"
                            ], content: v => v.Text(text: user.DisplayName.Length > 0 ? user.DisplayName[..1].ToUpper() : "?"));

                            view.Column(["gap-0 min-w-0 flex-1"], content: v =>
                            {
                                v.Text(["text-sm font-semibold text-[--text-primary] truncate"], user.DisplayName);
                                v.Text(["text-[11px] text-[--text-tertiary]"],
                                    profile?.ProfileText.Length > 0
                                        ? (profile.ProfileText.Length > 60 ? profile.ProfileText[..60] + "\u2026" : profile.ProfileText)
                                        : "(no profile yet)");
                            });
                        });

                        view.Row(["items-center gap-2 shrink-0"], content: view =>
                        {
                            view.Box([$"px-2 py-0.5 rounded-md text-[10px] font-semibold uppercase tracking-wider {roleStyle}"],
                                content: v => v.Text(text: user.Role.ToString()));

                            var currentUser = user;
                            view.Row(["gap-1"], content: view =>
                            {
                                foreach (var role in new[] { UserRole.Participant, UserRole.Organiser, UserRole.Judge, UserRole.Admin })
                                {
                                    if (role == currentUser.Role) { continue; }
                                    var targetRole = role;
                                    view.Box([
                                        "px-2 py-1 rounded text-[10px] cursor-pointer",
                                        "text-[--text-brand-secondary] hover:bg-[--bg-brand-primary] hover:text-[--text-brand-primary]",
                                        "transition-colors"
                                    ], onClick: async () => await UpdateUserRoleAsync(currentUser.Id, targetRole),
                                        content: v => v.Text(text: $"\u2192 {role}"));
                                }
                            });
                        });
                    });
                }
            });
        });
    }

    private void RenderStatsSection(UIView view)
    {
        view.Box(["grid grid-cols-2 md:grid-cols-4 gap-3"], content: view =>
        {
            AdminStat(view, "Users", _users.Value.Count, "users");
            AdminStat(view, "Hackathons", _hackathons.Value.Count, "trophy");
            AdminStat(view, "Teams", _teams.Value.Count, "users-round");
            AdminStat(view, "Submissions", _submissions.Value.Count, "file-text");
        });
    }

    private static void AdminStat(UIView view, string label, int value, string icon)
    {
        view.Column([
            "bg-[--bg-card] border border-[--border-secondary] rounded-xl p-4 gap-2 shadow-sm"
        ], content: view =>
        {
            view.Row(["items-center gap-2"], content: v =>
            {
                v.Icon(["w-4 h-4 text-[--text-brand-secondary]"], name: icon);
                v.Text(["text-xs font-medium text-[--text-tertiary] uppercase tracking-wider"], label);
            });
            view.Text(["text-2xl font-bold text-[--text-primary] tabular-nums"], value.ToString());
        });
    }
}
