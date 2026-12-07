(function () {
  "use strict";

  var root = document.documentElement;
  var appRoot = document.getElementById("app_root");
  var modalRoot = document.getElementById("modal_root");
  var openModals = [];
  var lastTrigger = null;

  function qs(selector, scope) { return (scope || document).querySelector(selector); }
  function qsa(selector, scope) { return Array.prototype.slice.call((scope || document).querySelectorAll(selector)); }

  function focusables(scope) {
    return qsa('a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])', scope)
      .filter(function (el) { return el.offsetParent !== null; });
  }

  function setInert() {
    if (!appRoot) return;
    if (openModals.length > 0) appRoot.setAttribute("inert", "");
    else appRoot.removeAttribute("inert");
  }

  function openModal(modal, trigger) {
    if (!modal) return;
    if (modalRoot && modal.parentElement !== modalRoot) modalRoot.appendChild(modal);
    lastTrigger = trigger || document.activeElement;
    modal.hidden = false;
    modal.__trigger = lastTrigger;
    openModals.push(modal);
    setInert();
    var items = focusables(modal);
    var target = qs("[autofocus]", modal) || items[1] || items[0];
    if (target) target.focus();
  }

  function closeModal(modal) {
    if (!modal) return;
    modal.hidden = true;
    openModals = openModals.filter(function (m) { return m !== modal; });
    setInert();
    if (modal.__trigger && document.contains(modal.__trigger)) modal.__trigger.focus();
  }

  document.addEventListener("click", function (event) {
    var opener = event.target.closest("[data-open-modal]");
    if (opener) {
      event.preventDefault();
      openModal(document.getElementById(opener.getAttribute("data-open-modal")), opener);
      return;
    }
    var closer = event.target.closest("[data-close-modal]");
    if (closer) {
      closeModal(closer.closest(".modal"));
      return;
    }
    if (event.target.classList && event.target.classList.contains("modal")) closeModal(event.target);
  });

  document.addEventListener("keydown", function (event) {
    var top = openModals[openModals.length - 1];
    if (!top || event.defaultPrevented) return;
    if (event.key === "Escape") {
      event.preventDefault();
      closeModal(top);
    } else if (event.key === "Tab") {
      var items = focusables(top);
      if (items.length === 0) return;
      var first = items[0];
      var last = items[items.length - 1];
      if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last.focus(); }
      else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus(); }
    }
  });

  var confirmModal = null;
  var pendingConfirm = null;
  var bypassConfirm = false;

  document.addEventListener("click", function (event) {
    var source = event.target.closest("[data-confirm]");
    if (!source || bypassConfirm) return;
    event.preventDefault();
    confirmModal = document.getElementById("confirm_dialog");
    if (!confirmModal) return;
    pendingConfirm = source;
    qs("#confirm_message", confirmModal).textContent = source.getAttribute("data-confirm");
    var action = qs("#confirm_accept .btn_label, #confirm_accept .btn_label_long", confirmModal);
    if (action) action.textContent = source.getAttribute("data-confirm-action") || "Confirm";
    openModal(confirmModal, source);
  });

  document.addEventListener("click", function (event) {
    if (!event.target.closest("#confirm_accept")) return;
    var source = pendingConfirm;
    closeModal(confirmModal);
    pendingConfirm = null;
    if (!source) return;
    bypassConfirm = true;
    if (source.form) source.form.requestSubmit(source.type === "submit" ? source : undefined);
    else source.click();
    bypassConfirm = false;
  });

  document.addEventListener("submit", function (event) {
    var form = event.target;
    if (!(form instanceof HTMLFormElement) || form.method.toLowerCase() !== "post") return;
    if (form.dataset.submitting === "true") {
      event.preventDefault();
      return;
    }
    form.dataset.submitting = "true";
    setTimeout(function () {
      qsa('button[type="submit"], button:not([type])', form).forEach(function (button) {
        button.setAttribute("data-loading", "true");
        button.setAttribute("aria-busy", "true");
        button.disabled = true;
      });
    }, 0);
  });

  window.addEventListener("pageshow", function (event) {
    if (!event.persisted) return;
    qsa("form[data-submitting]").forEach(function (form) {
      delete form.dataset.submitting;
      qsa("[data-loading]", form).forEach(function (button) {
        button.removeAttribute("data-loading");
        button.removeAttribute("aria-busy");
        button.disabled = false;
      });
    });
  });

  document.addEventListener("click", function (event) {
    var toggle = event.target.closest("[data-toggle-password]");
    if (!toggle) return;
    var input = document.getElementById(toggle.getAttribute("data-toggle-password"));
    if (!input) return;
    var show = input.type === "password";
    input.type = show ? "text" : "password";
    toggle.setAttribute("aria-pressed", String(show));
    var label = show ? "Hide Password" : "Show Password";
    toggle.setAttribute("aria-label", label);
    toggle.setAttribute("title", label);
  });

  document.addEventListener("click", function (event) {
    var input = event.target;
    if (!(input instanceof HTMLInputElement)) return;
    if (["date", "time", "datetime-local"].indexOf(input.type) === -1) return;
    if (typeof input.showPicker === "function") {
      try { input.showPicker(); } catch (error) { }
    }
  });

  document.addEventListener("click", function (event) {
    var trigger = event.target.closest("[data-file-trigger]");
    if (!trigger) return;
    var input = document.getElementById(trigger.getAttribute("data-file-trigger"));
    if (input) input.click();
  });

  document.addEventListener("change", function (event) {
    var input = event.target;
    if (!(input instanceof HTMLInputElement) || input.type !== "file" || !input.hasAttribute("data-auto-submit")) return;
    var file = input.files && input.files[0];
    if (!file) return;
    var max = Number(input.getAttribute("data-max-bytes")) || 0;
    var types = (input.getAttribute("accept") || "").split(",");
    if (max && file.size > max) {
      showToast("Choose an image of " + Math.round(max / 1048576) + " MB or less.", "error");
      input.value = "";
      return;
    }
    if (types.length && types.indexOf(file.type) === -1) {
      showToast("Choose a PNG, JPG or WebP image.", "error");
      input.value = "";
      return;
    }
    if (input.form) input.form.requestSubmit();
  });

  (function sidebar() {
    var root = document.getElementById("app_root");
    var toggle = document.getElementById("side_toggle");
    var nav = document.getElementById("side_nav");
    var scrim = document.getElementById("side_scrim");
    if (!root || !toggle || !nav || !scrim) return;
    var wide = window.matchMedia("(min-width: 48rem)");

    function setOpen(open) {
      root.setAttribute("data-sidebar-open", open ? "true" : "false");
      toggle.setAttribute("aria-expanded", open ? "true" : "false");
      toggle.setAttribute("aria-label", open ? "Close Menu" : "Open Menu");
      scrim.hidden = !open;
      if (open) {
        var first = nav.querySelector("a");
        if (first) first.focus();
      }
    }

    toggle.addEventListener("click", function () {
      setOpen(toggle.getAttribute("aria-expanded") !== "true");
    });
    scrim.addEventListener("click", function () { setOpen(false); });
    nav.addEventListener("click", function (event) {
      if (event.target.closest("a")) setOpen(false);
    });
    document.addEventListener("keydown", function (event) {
      if (event.key !== "Escape" || event.defaultPrevented) return;
      if (toggle.getAttribute("aria-expanded") !== "true") return;
      setOpen(false);
      toggle.focus();
    });
    wide.addEventListener("change", function () { if (wide.matches) setOpen(false); });
  })();

  function applyTheme(theme) {
    root.dataset.theme = theme;
    try { localStorage.setItem("stt_theme", theme); } catch (error) { }
    qsa("[data-theme-toggle]").forEach(function (button) {
      var dark = theme === "dark";
      var label = dark ? "Switch To Light Theme" : "Switch To Dark Theme";
      button.setAttribute("aria-label", label);
      button.setAttribute("title", label);
      qsa(".theme_sun", button).forEach(function (el) { el.hidden = !dark; });
      qsa(".theme_moon", button).forEach(function (el) { el.hidden = dark; });
    });
  }

  document.addEventListener("click", function (event) {
    if (!event.target.closest("[data-theme-toggle]")) return;
    applyTheme(root.dataset.theme === "dark" ? "light" : "dark");
  });

  var trigger = document.getElementById("profile_trigger");
  var list = document.getElementById("profile_list");

  function menuItems() { return qsa('[role="menuitem"]', list); }

  function setMenu(open, focusFirst) {
    if (!trigger || !list) return;
    list.hidden = !open;
    trigger.setAttribute("aria-expanded", String(open));
    if (open && focusFirst) { var items = menuItems(); if (items[0]) items[0].focus(); }
    if (!open) trigger.focus();
  }

  if (trigger && list) {
    trigger.addEventListener("click", function () { setMenu(list.hidden, false); });
    trigger.addEventListener("keydown", function (event) {
      if (event.key === "ArrowDown") { event.preventDefault(); setMenu(true, true); }
    });
    list.addEventListener("keydown", function (event) {
      var items = menuItems();
      var index = items.indexOf(document.activeElement);
      if (event.key === "ArrowDown") { event.preventDefault(); items[(index + 1) % items.length].focus(); }
      else if (event.key === "ArrowUp") { event.preventDefault(); items[(index - 1 + items.length) % items.length].focus(); }
      else if (event.key === "Home") { event.preventDefault(); items[0].focus(); }
      else if (event.key === "End") { event.preventDefault(); items[items.length - 1].focus(); }
      else if (event.key === "Escape") { event.preventDefault(); setMenu(false, false); }
      else if (event.key === "Tab") { list.hidden = true; trigger.setAttribute("aria-expanded", "false"); }
    });
    document.addEventListener("click", function (event) {
      if (!list.hidden && !event.target.closest(".profile_menu")) {
        list.hidden = true;
        trigger.setAttribute("aria-expanded", "false");
      }
    });
  }

  document.addEventListener("click", function (event) {
    var toggle = event.target.closest("[data-toggle-panel]");
    if (!toggle) return;
    var panel = document.getElementById(toggle.getAttribute("data-toggle-panel"));
    if (!panel) return;
    var open = panel.hidden;
    panel.hidden = !open;
    toggle.setAttribute("aria-expanded", String(open));
  });

  function showToast(message, kind) {
    var region = document.getElementById("toast_region");
    if (!region || !message) return;
    var toast = document.createElement("div");
    var type = kind === "error" ? "error" : "success";
    toast.className = "toast toast_" + type;
    toast.setAttribute("role", type === "error" ? "alert" : "status");
    var icon = type === "error" ? "alert" : "check_circle";
    toast.innerHTML = '<svg class="icon" viewBox="0 0 24 24" aria-hidden="true" focusable="false">' + (window.__icons && window.__icons[icon] ? window.__icons[icon] : "") + "</svg>";
    var text = document.createElement("span");
    text.textContent = message;
    toast.appendChild(text);
    region.appendChild(toast);
    setTimeout(function () { toast.remove(); }, type === "error" ? 7000 : 4500);
  }
  window.showToast = showToast;

  function setupMarquees() {
    qsa(".marquee").forEach(function (box) {
      var inner = qs(".marquee_inner", box);
      if (!inner) return;
      box.classList.remove("is_sliding");
      var overflow = inner.scrollWidth - box.clientWidth;
      if (overflow > 2) {
        box.style.setProperty("--shift", overflow + "px");
        box.classList.add("is_sliding");
      }
    });
  }

  var resizeTimer = null;
  window.addEventListener("resize", function () {
    clearTimeout(resizeTimer);
    resizeTimer = setTimeout(setupMarquees, 150);
  });

  document.addEventListener("DOMContentLoaded", function () {
    applyTheme(root.dataset.theme === "light" ? "light" : "dark");
    setupMarquees();
    var initial = document.getElementById("initial_toast");
    if (initial) {
      try {
        var data = JSON.parse(initial.textContent || "{}");
        showToast(data.message, data.kind);
      } catch (error) { }
    }
  });
  (function file_drop() {
    function format_size(bytes) {
      if (bytes >= 1048576) return (bytes / 1048576).toFixed(1) + " MB";
      return Math.max(1, Math.round(bytes / 1024)) + " KB";
    }

    function drop_of(target) {
      return target && target.closest ? target.closest("[data-file-drop]") : null;
    }

    function sync(drop) {
      var input = qs('input[type="file"]', drop);
      var name = qs("[data-file-name]", drop);
      var file = input && input.files && input.files[0];
      drop.classList.toggle("has_file", !!file);
      if (name) {
        name.hidden = !file;
        name.textContent = file ? file.name + " (" + format_size(file.size) + ")" : "";
      }
      var clear = qs("[data-file-clear]", drop);
      if (clear) clear.hidden = !file;
      var submit = input && input.form ? qs('button[type="submit"]', input.form) : null;
      if (submit && !drop.hasAttribute("data-file-optional")) submit.disabled = !file;
    }

    qsa("[data-file-drop]").forEach(sync);

    document.addEventListener("change", function (event) {
      var drop = drop_of(event.target);
      if (drop) sync(drop);
    });

    document.addEventListener("click", function (event) {
      var clear = event.target.closest ? event.target.closest("[data-file-clear]") : null;
      var drop = clear ? drop_of(clear) : null;
      if (!drop) return;
      var input = qs('input[type="file"]', drop);
      if (input) input.value = "";
      sync(drop);
    });

    document.addEventListener("keydown", function (event) {
      if (event.key !== "Enter" && event.key !== " ") return;
      var area = event.target.closest ? event.target.closest(".file_drop_area") : null;
      if (!area) return;
      event.preventDefault();
      area.click();
    });

    ["dragenter", "dragover"].forEach(function (type) {
      document.addEventListener(type, function (event) {
        var drop = drop_of(event.target);
        if (!drop) return;
        event.preventDefault();
        drop.classList.add("is_over");
      });
    });

    document.addEventListener("dragleave", function (event) {
      var drop = drop_of(event.target);
      if (drop && !drop.contains(event.relatedTarget)) drop.classList.remove("is_over");
    });

    document.addEventListener("drop", function (event) {
      var drop = drop_of(event.target);
      if (!drop) return;
      event.preventDefault();
      drop.classList.remove("is_over");
      var input = qs('input[type="file"]', drop);
      var files = event.dataTransfer && event.dataTransfer.files;
      if (!input || !files || files.length === 0) return;
      var transfer = new DataTransfer();
      transfer.items.add(files[0]);
      input.files = transfer.files;
      sync(drop);
    });
  })();

})();
