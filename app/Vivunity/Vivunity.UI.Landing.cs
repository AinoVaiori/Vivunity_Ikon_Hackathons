public partial class VivunityApp
{
    private void RenderLandingPage(UIView view)
    {
        view.Column([
            "flex-1 min-h-screen bg-[--bg-background]",
            "bg-[radial-gradient(ellipse_at_top,_var(--bg-brand-primary)_0%,_var(--bg-background)_50%,_var(--bg-background)_100%)]",
            "relative overflow-hidden"
        ], content: view =>
        {
            view.Box([
                "absolute top-0 left-1/2 -translate-x-1/2 w-[800px] h-[800px]",
                "bg-[radial-gradient(circle,_var(--brand-200)_0%,_transparent_60%)]",
                "opacity-40 blur-3xl pointer-events-none"
            ]);
            view.Box([
                "absolute top-40 right-0 w-[400px] h-[400px]",
                "bg-[radial-gradient(circle,_var(--brand-300)_0%,_transparent_70%)]",
                "opacity-30 blur-3xl pointer-events-none"
            ]);

            view.Column([
                "relative z-10 flex-1 items-center justify-center gap-12 px-6 py-20"
            ], content: view =>
            {
                view.Column(["items-center gap-6 max-w-[720px] text-center"], content: view =>
                {
                    view.Box([
                        "inline-flex items-center gap-2 px-3 py-1 rounded-full",
                        "bg-[--bg-card]/70 backdrop-blur-sm border border-[--border-brand-secondary]",
                        "text-xs font-medium text-[--text-brand-primary] shadow-sm"
                    ], content: v =>
                    {
                        v.Icon(["w-3 h-3"], name: "sparkles");
                        v.Text(text: "AI-native hackathon platform");
                    });

                    view.Text([
                        "text-6xl md:text-7xl font-extrabold tracking-tight text-[--text-primary] font-heading leading-[1.05]"
                    ], "Hackathons that run themselves.");

                    view.Text([
                        "text-lg md:text-xl text-[--text-secondary] leading-relaxed max-w-[600px]"
                    ], "Write your profile in plain words and let AI find your team. Organisers describe their event and the AI builds it. Judges review AI-scored submissions in minutes, not hours.");
                });

                view.Row(["gap-3 flex-wrap justify-center"], content: view =>
                {
                    view.Box([
                        "group inline-flex items-center gap-2 px-6 py-3 rounded-xl cursor-pointer",
                        "bg-[--bg-brand-solid] hover:bg-[--bg-brand-solid-hover] text-white font-semibold text-base",
                        "shadow-[0_8px_24px_-6px_rgba(126,86,216,0.5)] hover:shadow-[0_12px_32px_-6px_rgba(126,86,216,0.6)]",
                        "transition-all duration-200"
                    ], onClick: async () => { NavigateTo(VivPage.Profile); }, content: v =>
                    {
                        v.Text(text: "Get started");
                        v.Icon(["w-4 h-4 transition-transform group-hover:translate-x-0.5"], name: "arrow-right");
                    });

                    view.Box([
                        "inline-flex items-center gap-2 px-6 py-3 rounded-xl cursor-pointer",
                        "bg-[--bg-card] border border-[--border-secondary] text-[--text-primary] font-semibold text-base",
                        "shadow-sm hover:shadow-md hover:border-[--border-primary]",
                        "transition-all duration-200"
                    ], onClick: async () => { NavigateTo(VivPage.Hackathons); }, content: v =>
                    {
                        v.Icon(["w-4 h-4 text-[--text-brand-secondary]"], name: "trophy");
                        v.Text(text: "Browse hackathons");
                    });
                });

                view.Box([
                    "grid grid-cols-1 md:grid-cols-3 gap-4 mt-12 max-w-[960px] w-full"
                ], content: view =>
                {
                    FeatureCard(view, "sparkles", "AI match analysis",
                        "Write your profile in plain words. Our AI reads both profiles and explains why two people would work well together \u2014 with red flags and suggested roles.");
                    FeatureCard(view, "message-square-text", "Conversational organiser",
                        "No 20-tab dashboard. Describe your hackathon: \u201c36 hours, AI theme, Helsinki, workshop on LLM APIs.\u201d The AI builds schedule, tracks, prizes, FAQ, rules \u2014 all of it.");
                    FeatureCard(view, "gavel", "AI-assisted judging",
                        "Judges review AI pre-scores with rationale, adjust what they disagree with. Hours of judging become minutes.");
                });

                view.Row([
                    "mt-16 flex items-center gap-2 text-xs text-[--text-quaternary]"
                ], content: view =>
                {
                    view.Text(text: "Built with");
                    view.Box(["px-2 py-0.5 rounded bg-[--bg-muted] border border-[--border-secondary] text-[--text-tertiary] font-mono"],
                        content: v => v.Text(text: "Ikon.AI"));
                });
            });
        });
    }

    private static void FeatureCard(UIView view, string icon, string title, string description)
    {
        view.Column([
            "group bg-[--bg-card]/80 backdrop-blur-sm rounded-2xl p-6 gap-3",
            "border border-[--border-secondary] hover:border-[--border-brand-secondary]",
            "shadow-sm hover:shadow-lg transition-all duration-300",
            "hover:-translate-y-0.5"
        ], content: view =>
        {
            view.Box([
                "w-10 h-10 rounded-xl flex items-center justify-center",
                "bg-gradient-to-br from-[--bg-brand-secondary] to-[--bg-brand-hover]",
                "group-hover:from-[--bg-brand-hover] group-hover:to-[--bg-brand-hover]",
                "transition-colors duration-300"
            ], content: v => v.Icon(["w-5 h-5 text-[--text-brand-primary]"], name: icon));

            view.Text([
                "text-base font-semibold text-[--text-primary] tracking-tight"
            ], title);

            view.Text([
                "text-sm text-[--text-tertiary] leading-relaxed"
            ], description);
        });
    }
}
