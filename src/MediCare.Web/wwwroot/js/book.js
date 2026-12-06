document.addEventListener('DOMContentLoaded', function () {
  var el = document.getElementById('calendar');
  var dlg = document.getElementById('confirm-dialog');
  if (!el || !dlg) return;

  var calendar = new FullCalendar.Calendar(el, {
    initialView: window.matchMedia('(max-width: 700px)').matches ? 'timeGridDay' : 'timeGridWeek',
    headerToolbar: { left: 'prev,next today', center: 'title', right: 'timeGridWeek,timeGridDay' },
    allDaySlot: false,
    nowIndicator: true,
    height: 'auto',
    slotDuration: el.dataset.slot,
    eventInteractive: true,                 // keyboard accessible events
    events: el.dataset.slotsUrl,            // GET ?start=&end=
    eventClick: function (info) {
      var p = info.event.extendedProps;
      if (!p.available) return;
      document.getElementById('dlg-start').value = p.startUtc;
      document.getElementById('dlg-when').textContent = info.event.start.toLocaleString([], {
        weekday: 'long', day: 'numeric', month: 'long', hour: '2-digit', minute: '2-digit'
      });
      dlg.showModal();
    }
  });
  calendar.render();

  if (el.dataset.prefillStart) {
    document.getElementById('dlg-start').value = el.dataset.prefillStart;
    document.getElementById('dlg-when').textContent = el.dataset.prefillWhen || el.dataset.prefillStart;
    dlg.showModal();
  }

  dlg.querySelectorAll('[data-close]').forEach(function (b) { b.addEventListener('click', function () { dlg.close(); }); });
});
