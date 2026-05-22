public partial class VivunityApp
{
    private void RenderFaqPage(UIView view)
    {
        StaticPage(view, "Frequently asked questions", "help-circle",
        [
            ("What is Vivunity?",
                "An AI-native hackathon platform. Write a plain-text profile and our LLM matches you with compatible teammates. Organisers describe their hackathon in chat and the AI builds the schedule, tracks, prizes, FAQ, and rules. Judges review AI pre-scored submissions."),
            ("How does the matching work?",
                "Unlike traditional platforms with rigid 20-question forms, Vivunity reads your free-text profile with Claude and produces a compatibility analysis for every candidate \u2014 including red flags and suggested roles. The more specific your profile, the better your matches."),
            ("Is my data private?",
                "Profile text is visible to other users for matching purposes. Direct messages are private between sender and recipient. Organisers only see team and submission data for their own hackathons. Admins can see user roles and platform stats. See the Privacy Policy for details."),
            ("Can I delete my account?",
                "Yes. Message an admin to remove your account and all associated data."),
            ("How do I create a hackathon?",
                "Any user with the Organiser role can create hackathons from the Manage page. Admins can promote users via the Admin Panel. From the organiser page, describe your hackathon in chat \u2014 the AI co-pilot builds everything for you."),
            ("What happens with my submission after judging?",
                "Submissions are scored by both AI pre-scoring and human judges. Final scores are visible on the leaderboard. Your submission stays in the system as part of your profile history."),
            ("Do I own my submissions?",
                "Yes. You retain all rights to code and content you submit. Sponsors may offer prizes in exchange for additional rights \u2014 see each prize description for details."),
            ("How do I report a bug or give feedback?",
                "Use the feedback form on your dashboard, or message an organiser. For platform-level issues, contact an admin.")
        ]);
    }

    private void RenderPrivacyPage(UIView view)
    {
        StaticPage(view, "Privacy policy", "shield",
        [
            ("Placeholder \u2014 update before launch",
                "This is a demo installation. Replace this page with your actual privacy policy before shipping to real users. Topics to cover: what data you collect, how it's stored, third-party sharing, retention periods, user rights (access, deletion, export), GDPR and local compliance, cookie usage, and contact information for privacy inquiries."),
            ("What Vivunity stores",
                "Profile text, avatar, skills and interests, hackathon applications, team memberships, direct messages, submissions, judging scores, feedback responses. All data lives in a managed Postgres database and is not shared with third parties except the LLM provider (Anthropic) when you trigger AI features."),
            ("AI data handling",
                "When you click \u201cFind matches\u201d or \u201cReview my profile\u201d, your profile text and the matched user's profile text are sent to Claude (Anthropic). Anthropic's data handling policies apply. Vivunity does not train any models on your data."),
            ("Data retention",
                "Placeholder. Specify your retention policy here."),
            ("Your rights",
                "Placeholder. List user rights under applicable law.")
        ]);
    }

    private void RenderTermsPage(UIView view)
    {
        StaticPage(view, "Terms of use", "scroll-text",
        [
            ("Placeholder \u2014 update before launch",
                "This is a demo installation. Replace this page with your actual terms of service before shipping to real users."),
            ("Acceptable use",
                "Don't harass or discriminate against other users. Don't submit malicious code or attempt to exploit the platform. Don't impersonate other people. Organisers must follow ethical standards when designing hackathons."),
            ("Ownership",
                "You retain ownership of code and content you submit. The platform retains aggregate usage statistics and anonymized analytics. See sponsor prize terms for any prize-specific licensing."),
            ("Account termination",
                "We may suspend accounts that violate these terms. You can delete your own account at any time by contacting an admin."),
            ("Limitation of liability",
                "Placeholder. Specify your disclaimer here."),
            ("Governing law",
                "Placeholder. Specify your governing jurisdiction here.")
        ]);
    }

    private void StaticPage(UIView view, string title, string icon, IReadOnlyList<(string Heading, string Body)> sections)
    {
        view.Column(["flex-1 p-8 max-w-[760px] mx-auto gap-6 w-full"], content: view =>
        {
            view.Box([
                "inline-flex items-center gap-1.5 px-2.5 py-1.5 rounded-lg w-fit cursor-pointer",
                "text-xs font-medium text-[--text-tertiary] hover:text-[--text-primary]",
                "hover:bg-[--bg-secondary] transition-colors"
            ], onClick: async () =>
            {
                var back = _previousPage.Value == _page.Value ? VivPage.Landing : _previousPage.Value;
                NavigateTo(back);
            }, content: v =>
            {
                v.Icon(["w-3.5 h-3.5"], name: "arrow-left");
                v.Text(text: "Back");
            });

            view.Row(["items-center gap-3"], content: view =>
            {
                view.Box([
                    "w-10 h-10 rounded-xl flex items-center justify-center",
                    "bg-gradient-to-br from-[--bg-brand-secondary] to-[--bg-brand-hover]"
                ], content: v => v.Icon(["w-5 h-5 text-[--text-brand-primary]"], name: icon));

                view.Text(["text-3xl font-bold tracking-tight text-[--text-primary] font-heading"], title);
            });

            view.Column(["gap-4 mt-4"], content: view =>
            {
                foreach (var section in sections)
                {
                    view.Column([
                        "bg-[--bg-card] border border-[--border-secondary] rounded-2xl p-6 gap-2 shadow-sm"
                    ], content: view =>
                    {
                        view.Text(["text-base font-semibold text-[--text-primary]"], section.Heading);
                        view.Text(["text-sm text-[--text-tertiary] leading-relaxed"], section.Body);
                    });
                }
            });
        });
    }
}
