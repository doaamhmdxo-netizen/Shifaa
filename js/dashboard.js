// ==========================================================
// dashboard.js: سلوك مشترك لكل صفحات الـ Dashboard
// (رسم الأيقونات + فتح وقفل الـ Sidebar على الموبايل + نظام التبويبات المنفصلة)
// ==========================================================

(function () {
  function initDashboard() {
    if (window.lucide) {
      window.lucide.createIcons();
    }

    const sidebar = document.getElementById("sidebar");
    const menuToggle = document.querySelector(".menu-toggle");

    function setOpen(isOpen) {
      if (!sidebar || !menuToggle) return;
      sidebar.classList.toggle("is-open", isOpen);
      document.body.classList.toggle("sidebar-open", isOpen);
      menuToggle.setAttribute("aria-expanded", String(isOpen));
    }

    if (sidebar && menuToggle) {
      menuToggle.addEventListener("click", function (event) {
        event.stopPropagation();
        setOpen(!sidebar.classList.contains("is-open"));
      });

      document.addEventListener("click", function (event) {
        if (!sidebar.contains(event.target)) {
          setOpen(false);
        }
      });

      document.addEventListener("keydown", function (event) {
        if (event.key === "Escape") {
          setOpen(false);
        }
      });
    }

    // نظام التبويبات المنفصلة (كل قسم في مكانه بدل صفحة واحدة طويلة)
    const panels = Array.from(document.querySelectorAll("[data-tab-panel]"));
    if (!panels.length) return;

    const panelNames = new Set(panels.map(p => p.dataset.tabPanel));

    function updateSidebarActive(activeTab) {
      if (!sidebar) return;
      const navItems = Array.from(sidebar.querySelectorAll(".sidebar-nav .nav-item, .sidebar-bottom .nav-item"));
      navItems.forEach(item => {
        const explicitTab = item.dataset.tabTarget || item.dataset.wfTab;
        const href = item.getAttribute("href") || "";
        const hashTab = href.includes("#") ? href.split("#")[1] : "";
        const isOverviewHome = activeTab === "overview" && !explicitTab && !hashTab &&
          (href.toLowerCase().includes("dashboard") || href.toLowerCase().includes("admin_overview"));

        const isMatch = explicitTab
          ? explicitTab === activeTab
          : (hashTab ? hashTab === activeTab : isOverviewHome);

        item.classList.toggle("active", isMatch);
        if (isMatch) item.setAttribute("aria-current", "page");
        else item.removeAttribute("aria-current");
      });
    }

    function activate(tabName, options) {
      const opts = options || { scrollTop: true, updateHash: true };
      const clean = String(tabName || "").replace(/^#/, "").trim();
      const resolved = panelNames.has(clean) ? clean : "overview";

      panels.forEach(panel => {
        const isCurrent = panel.dataset.tabPanel === resolved;
        panel.hidden = !isCurrent;
        panel.setAttribute("aria-hidden", String(!isCurrent));
      });

      updateSidebarActive(resolved);

      if (opts.updateHash !== false) {
        const nextUrl = resolved === "overview"
          ? location.pathname + location.search
          : `#${resolved}`;
        if ((location.hash || "") !== (resolved === "overview" ? "" : `#${resolved}`)) {
          history.replaceState(null, "", nextUrl);
        }
      }

      try {
        if (resolved === "chats" && window.ShifaaChat?.mount) {
          window.ShifaaChat.mount();
        }
        if ((resolved === "medical" || resolved === "settings") && window.ShifaaWorkflows?.renderPatientTab) {
          window.ShifaaWorkflows.renderPatientTab(resolved);
        }
      } catch (err) {
        console.error(err);
      }

      if (window.lucide) {
        window.lucide.createIcons();
      }
      if (opts.scrollTop !== false) {
        window.scrollTo({ top: 0, behavior: "smooth" });
      }
      setOpen(false);
    }

    window.ShifaaTabs = { activate };

    // التقاط الضغط على روابط التبويبات أو أزرار التنقل بين الأقسام
    document.addEventListener("click", function (event) {
      const targetBtn = event.target.closest("[data-tab-target]");
      if (targetBtn) {
        const targetTab = targetBtn.dataset.tabTarget;
        if (targetTab && panelNames.has(targetTab)) {
          event.preventDefault();
          activate(targetTab);
          return;
        }
      }

      const link = event.target.closest("a");
      if (!link) return;

      const href = link.getAttribute("href") || "";
      if (href.startsWith("#")) {
        const hashName = href.slice(1);
        if (panelNames.has(hashName)) {
          event.preventDefault();
          activate(hashName);
          return;
        }
      }

      // الرجوع إلى التبويب الرئيسي (لوحة المتابعة / الرئيسية / نظرة عامة) داخل نفس الصفحة
      if (link.closest(".sidebar") && !href.includes("#")) {
        try {
          const url = new URL(link.href, location.origin);
          if (url.pathname.toLowerCase() === location.pathname.toLowerCase()) {
            event.preventDefault();
            activate("overview");
          }
        } catch (_) { }
      }
    });

    window.addEventListener("hashchange", function () {
      activate(location.hash, { scrollTop: false, updateHash: false });
    });

    activate(location.hash, { scrollTop: false, updateHash: false });
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", initDashboard, { once: true });
  } else {
    initDashboard();
  }
})();
