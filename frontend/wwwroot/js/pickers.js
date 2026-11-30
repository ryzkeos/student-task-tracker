(function () {
  "use strict";

  var MONTHS = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
  var WEEKDAYS = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
  var active = null;

  function pad(n) { return n < 10 ? "0" + n : String(n); }

  function icon(name) {
    var map = window.__icons || {};
    return '<svg class="icon" viewBox="0 0 24 24" aria-hidden="true" focusable="false">' + (map[name] || "") + "</svg>";
  }

  function iso(p) { return p.y + "-" + pad(p.m) + "-" + pad(p.d); }
  function daysIn(y, m) { return new Date(y, m, 0).getDate(); }
  function fromDate(dt) { return { y: dt.getFullYear(), m: dt.getMonth() + 1, d: dt.getDate() }; }
  function addDays(p, n) { return fromDate(new Date(p.y, p.m - 1, p.d + n)); }

  function addMonths(p, n) {
    var first = new Date(p.y, p.m - 1 + n, 1);
    var y = first.getFullYear();
    var m = first.getMonth() + 1;
    return { y: y, m: m, d: Math.min(p.d, daysIn(y, m)) };
  }

  function parseDate(value) {
    var match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value || "");
    if (!match) return null;
    var y = +match[1], m = +match[2], d = +match[3];
    var dt = new Date(y, m - 1, d);
    if (dt.getFullYear() !== y || dt.getMonth() !== m - 1 || dt.getDate() !== d) return null;
    return { y: y, m: m, d: d };
  }

  function parseTime(value) {
    var match = /^(\d{2}):(\d{2})$/.exec(value || "");
    if (!match) return null;
    var h = +match[1], min = +match[2];
    if (h > 23 || min > 59) return null;
    return { h: h, min: min };
  }

  function formatDate(p) { return MONTHS[p.m - 1].slice(0, 3) + " " + p.d + ", " + p.y; }
  function formatTime(t) { return (t.h % 12 || 12) + ":" + pad(t.min) + " " + (t.h < 12 ? "AM" : "PM"); }

  function fieldOf(trigger) { return trigger.closest("[data-picker-field]"); }
  function valueInput(field) { return field.querySelector("[data-picker-value]"); }

  function setValue(field, value, silent) {
    var kind = field.getAttribute("data-picker-field");
    var input = valueInput(field);
    var display = "";
    if (kind === "date") {
      var d = parseDate(value);
      display = d ? formatDate(d) : "";
    } else {
      var t = parseTime(value);
      display = t ? formatTime(t) : "";
    }
    input.value = display ? value : "";
    field.querySelector("[data-picker-text]").textContent = display;
    field.classList.toggle("ui_field_filled", display !== "");
    if (!silent) input.dispatchEvent(new Event("change", { bubbles: true }));
  }

  function syncDatetime(group) {
    var combined = group.querySelector("[data-datetime-value]");
    var dateField = group.querySelector('[data-picker-field="date"]');
    var timeField = group.querySelector('[data-picker-field="time"]');
    var d = valueInput(dateField).value;
    var t = valueInput(timeField).value;
    if (d && !t) {
      t = timeField.querySelector("[data-picker]").getAttribute("data-default-time");
      if (!parseTime(t)) t = "09:00";
      setValue(timeField, t, true);
    }
    combined.value = d && t ? d + "T" + t : "";
  }

  document.addEventListener("change", function (event) {
    var target = event.target;
    if (!target.closest || target.hasAttribute("data-datetime-value")) return;
    var group = target.closest('[data-picker-group="datetime"]');
    if (group) syncDatetime(group);
  });

  function focusables(scope) {
    return Array.prototype.slice.call(scope.querySelectorAll("button:not([disabled]), select:not([disabled])"))
      .filter(function (el) { return el.getAttribute("tabindex") !== "-1"; });
  }

  function position() {
    if (!active) return;
    var panel = active.panel;
    var rect = active.trigger.getBoundingClientRect();
    var vw = window.innerWidth;
    var vh = window.innerHeight;
    var pw = panel.offsetWidth;
    var ph = panel.offsetHeight;
    var left = Math.min(Math.max(8, rect.left), Math.max(8, vw - pw - 8));
    var below = vh - rect.bottom - 8;
    var above = rect.top - 8;
    var top = ph <= below || below >= above ? rect.bottom + 4 : rect.top - ph - 4;
    top = Math.max(8, Math.min(top, vh - ph - 8));
    panel.style.left = left + "px";
    panel.style.top = top + "px";
    panel.style.visibility = "visible";
  }

  function onScroll(event) {
    if (active && !active.panel.contains(event.target)) position();
  }

  function onPointerDown(event) {
    if (!active) return;
    if (active.panel.contains(event.target) || active.trigger.contains(event.target)) return;
    closePopover(false);
  }

  function onKeyDown(event) {
    if (!active) return;
    if (event.key === "Escape") {
      event.preventDefault();
      event.stopPropagation();
      closePopover(true);
      return;
    }
    if (event.key === "Tab") {
      var items = focusables(active.panel);
      if (items.length === 0) return;
      var first = items[0];
      var last = items[items.length - 1];
      var current = document.activeElement;
      if (!active.panel.contains(current)) {
        event.preventDefault();
        first.focus();
      } else if (event.shiftKey && current === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && current === last) {
        event.preventDefault();
        first.focus();
      }
    }
  }

  function closePopover(returnFocus) {
    if (!active) return;
    var current = active;
    active = null;
    document.removeEventListener("pointerdown", onPointerDown, true);
    document.removeEventListener("keydown", onKeyDown, true);
    window.removeEventListener("resize", position);
    window.removeEventListener("scroll", onScroll, true);
    current.panel.remove();
    current.scrim.remove();
    current.trigger.setAttribute("aria-expanded", "false");
    current.field.classList.remove("is_open");
    if (returnFocus !== false) current.trigger.focus();
  }

  function openPopover(trigger, field, extraClass, label) {
    closePopover(false);
    var scrim = document.createElement("div");
    scrim.className = "popover_scrim";
    var panel = document.createElement("div");
    panel.className = "popover " + extraClass;
    panel.setAttribute("role", "dialog");
    panel.setAttribute("aria-label", label);
    panel.style.visibility = "hidden";
    document.body.appendChild(scrim);
    document.body.appendChild(panel);
    active = { trigger: trigger, field: field, panel: panel, scrim: scrim };
    trigger.setAttribute("aria-expanded", "true");
    field.classList.add("is_open");
    document.addEventListener("pointerdown", onPointerDown, true);
    document.addEventListener("keydown", onKeyDown, true);
    window.addEventListener("resize", position);
    window.addEventListener("scroll", onScroll, true);
    return panel;
  }

  function openDate(trigger) {
    var field = fieldOf(trigger);
    var selected = parseDate(valueInput(field).value);
    var today = fromDate(new Date());
    var focusP = selected || today;
    var view = { y: focusP.y, m: focusP.m };
    var panel = openPopover(trigger, field, "popover_date", "Choose Date");

    function choose(p) {
      setValue(field, iso(p));
      closePopover(true);
    }

    function render(focusTarget) {
      var from = Math.min(today.y - 10, view.y);
      var to = Math.max(today.y + 10, view.y);
      var monthOptions = MONTHS.map(function (name, i) {
        return '<option value="' + (i + 1) + '"' + (i + 1 === view.m ? " selected" : "") + ">" + name + "</option>";
      }).join("");
      var yearOptions = "";
      for (var y = from; y <= to; y++) yearOptions += '<option value="' + y + '"' + (y === view.y ? " selected" : "") + ">" + y + "</option>";

      var offset = new Date(view.y, view.m - 1, 1).getDay();
      var days = "";
      for (var b = 0; b < offset; b++) days += '<span class="picker_blank"></span>';
      for (var d = 1; d <= daysIn(view.y, view.m); d++) {
        var p = { y: view.y, m: view.m, d: d };
        var dow = new Date(p.y, p.m - 1, p.d).getDay();
        var isFocus = p.y === focusP.y && p.m === focusP.m && p.d === focusP.d;
        var isSelected = selected && selected.y === p.y && selected.m === p.m && selected.d === p.d;
        var isToday = p.y === today.y && p.m === today.m && p.d === today.d;
        days += '<button type="button" class="picker_day" data-date="' + iso(p) + '" tabindex="' + (isFocus ? "0" : "-1") + '"' +
          ' aria-pressed="' + (isSelected ? "true" : "false") + '"' + (isToday ? ' data-today="true"' : "") +
          ' aria-label="' + WEEKDAYS[dow] + ", " + MONTHS[p.m - 1] + " " + p.d + ", " + p.y + '">' + d + "</button>";
      }

      panel.innerHTML =
        '<div class="picker_head">' +
        '<button type="button" class="btn btn_ghost btn_icon btn_icon_small" data-nav="-1" aria-label="Previous Month" title="Previous Month">' + icon("back") + "</button>" +
        '<div class="picker_selects">' +
        '<span class="picker_select"><select data-month aria-label="Month">' + monthOptions + "</select>" + icon("chevron_down") + "</span>" +
        '<span class="picker_select"><select data-year aria-label="Year">' + yearOptions + "</select>" + icon("chevron_down") + "</span>" +
        "</div>" +
        '<button type="button" class="btn btn_ghost btn_icon btn_icon_small" data-nav="1" aria-label="Next Month" title="Next Month">' + icon("next") + "</button>" +
        "</div>" +
        '<div class="picker_weekdays" aria-hidden="true"><span>S</span><span>M</span><span>T</span><span>W</span><span>T</span><span>F</span><span>S</span></div>' +
        '<div class="picker_days" role="group" aria-label="' + MONTHS[view.m - 1] + " " + view.y + '">' + days + "</div>" +
        '<div class="row row_evenly">' +
        '<button type="button" class="btn btn_secondary" data-today>Today</button>' +
        '<button type="button" class="btn btn_secondary" data-clear>Clear</button>' +
        "</div>";

      position();
      if (focusTarget) {
        var target = panel.querySelector(focusTarget);
        if (target) target.focus();
      }
    }

    function move(p) {
      focusP = p;
      view = { y: p.y, m: p.m };
      render(".picker_day[tabindex=\"0\"]");
    }

    panel.addEventListener("click", function (event) {
      var nav = event.target.closest("[data-nav]");
      if (nav) {
        move(addMonths(focusP, +nav.getAttribute("data-nav")));
        return;
      }
      var day = event.target.closest(".picker_day");
      if (day) {
        choose(parseDate(day.getAttribute("data-date")));
        return;
      }
      if (event.target.closest("[data-today]")) {
        choose(today);
        return;
      }
      if (event.target.closest("[data-clear]")) {
        setValue(field, "");
        closePopover(true);
      }
    });

    panel.addEventListener("change", function (event) {
      var monthSelect = event.target.closest("[data-month]");
      var yearSelect = event.target.closest("[data-year]");
      if (!monthSelect && !yearSelect) return;
      var m = monthSelect ? +monthSelect.value : view.m;
      var y = yearSelect ? +yearSelect.value : view.y;
      view = { y: y, m: m };
      focusP = { y: y, m: m, d: Math.min(focusP.d, daysIn(y, m)) };
      render(monthSelect ? "[data-month]" : "[data-year]");
    });

    panel.addEventListener("keydown", function (event) {
      var day = event.target.closest && event.target.closest(".picker_day");
      if (!day) return;
      var p = parseDate(day.getAttribute("data-date"));
      var next = null;
      if (event.key === "ArrowLeft") next = addDays(p, -1);
      else if (event.key === "ArrowRight") next = addDays(p, 1);
      else if (event.key === "ArrowUp") next = addDays(p, -7);
      else if (event.key === "ArrowDown") next = addDays(p, 7);
      else if (event.key === "PageUp") next = addMonths(p, -1);
      else if (event.key === "PageDown") next = addMonths(p, 1);
      else if (event.key === "Enter") {
        event.preventDefault();
        choose(p);
        return;
      }
      if (next) {
        event.preventDefault();
        move(next);
      }
    });

    render(".picker_day[tabindex=\"0\"]");
  }

  function openTime(trigger) {
    var field = fieldOf(trigger);
    var current = parseTime(valueInput(field).value) || parseTime(trigger.getAttribute("data-default-time")) || { h: 9, min: 0 };
    var state = { h: current.h % 12 || 12, min: current.min, ap: current.h < 12 ? "AM" : "PM" };
    var panel = openPopover(trigger, field, "popover_time", "Choose Time");

    var minutes = [];
    for (var m = 0; m < 60; m += 5) minutes.push(m);
    if (minutes.indexOf(state.min) === -1) {
      minutes.push(state.min);
      minutes.sort(function (a, b) { return a - b; });
    }

    function column(key, label, values, shown) {
      var html = '<div class="picker_column" role="listbox" aria-label="' + label + '" data-col="' + key + '">';
      values.forEach(function (value) {
        html += '<button type="button" class="picker_option" role="option" data-value="' + value + '" aria-selected="' + (String(state[key]) === String(value) ? "true" : "false") + '">' + shown(value) + "</button>";
      });
      return html + "</div>";
    }

    var hours = [];
    for (var h = 1; h <= 12; h++) hours.push(h);

    panel.innerHTML =
      '<div class="picker_columns">' +
      column("h", "Hour", hours, String) +
      column("min", "Minute", minutes, pad) +
      column("ap", "AM or PM", ["AM", "PM"], String) +
      "</div>" +
      '<div class="row row_evenly">' +
      '<button type="button" class="btn btn_secondary" data-clear>Clear</button>' +
      '<button type="button" class="btn btn_primary" data-done>Done</button>' +
      "</div>";

    var columns = Array.prototype.slice.call(panel.querySelectorAll(".picker_column"));

    function reveal(col) {
      var option = col.querySelector('[aria-selected="true"]');
      if (option) col.scrollTop = Math.max(0, option.offsetTop - col.clientHeight / 2 + option.offsetHeight / 2);
    }

    position();
    columns.forEach(reveal);
    var firstSelected = columns[0].querySelector('[aria-selected="true"]');
    if (firstSelected) firstSelected.focus();

    panel.addEventListener("click", function (event) {
      var option = event.target.closest(".picker_option");
      if (option) {
        var col = option.parentElement;
        var key = col.getAttribute("data-col");
        state[key] = key === "ap" ? option.getAttribute("data-value") : +option.getAttribute("data-value");
        Array.prototype.forEach.call(col.children, function (item) {
          item.setAttribute("aria-selected", item === option ? "true" : "false");
        });
        return;
      }
      if (event.target.closest("[data-clear]")) {
        setValue(field, "");
        closePopover(true);
        return;
      }
      if (event.target.closest("[data-done]")) {
        var h24 = (state.h % 12) + (state.ap === "PM" ? 12 : 0);
        setValue(field, pad(h24) + ":" + pad(state.min));
        closePopover(true);
      }
    });

    panel.addEventListener("keydown", function (event) {
      var option = event.target.closest && event.target.closest(".picker_option");
      if (!option) return;
      var col = option.parentElement;
      var items = Array.prototype.slice.call(col.children);
      var index = items.indexOf(option);
      var colIndex = columns.indexOf(col);
      var target = null;
      if (event.key === "ArrowDown") target = items[Math.min(items.length - 1, index + 1)];
      else if (event.key === "ArrowUp") target = items[Math.max(0, index - 1)];
      else if (event.key === "ArrowRight" && colIndex < columns.length - 1) {
        var right = columns[colIndex + 1].children;
        target = right[Math.min(right.length - 1, index)];
      } else if (event.key === "ArrowLeft" && colIndex > 0) {
        var left = columns[colIndex - 1].children;
        target = left[Math.min(left.length - 1, index)];
      }
      if (target) {
        event.preventDefault();
        target.focus();
      }
    });
  }

  document.addEventListener("click", function (event) {
    var trigger = event.target.closest("[data-picker]");
    if (!trigger) return;
    event.preventDefault();
    if (active && active.trigger === trigger) {
      closePopover(true);
      return;
    }
    if (trigger.getAttribute("data-picker") === "date") openDate(trigger);
    else openTime(trigger);
  });

  document.addEventListener("keydown", function (event) {
    if (event.key !== "ArrowDown" || active) return;
    var trigger = event.target.closest && event.target.closest("[data-picker]");
    if (!trigger) return;
    event.preventDefault();
    trigger.click();
  });
})();
