/**
 * Dual Month Date Picker Component - Reusable JavaScript Library
 * Usage:
 *   const picker = new DualDatePicker('#dateInputWrapper', {
 *     startDate: new Date(2026, 0, 6),
 *     endDate: new Date(2026, 0, 13),
 *     onApply: (start, end, formattedStr) => console.log(formattedStr)
 *   });
 */

(function (global, factory) {
  if (typeof module === 'object' && typeof module.exports === 'object') {
    module.exports = factory();
  } else {
    global.DualDatePicker = factory();
  }
}(typeof window !== 'undefined' ? window : this, function () {

  const monthNames = [
    "January", "February", "March", "April", "May", "June",
    "July", "August", "September", "October", "November", "December"
  ];

  function isSameDate(a, b) {
    if (!a || !b) return false;
    return a.getFullYear() === b.getFullYear() &&
           a.getMonth() === b.getMonth() &&
           a.getDate() === b.getDate();
  }

  function isDateBefore(a, b) {
    if (!a || !b) return false;
    return new Date(a.getFullYear(), a.getMonth(), a.getDate()).getTime() <
           new Date(b.getFullYear(), b.getMonth(), b.getDate()).getTime();
  }

  function isDateAfter(a, b) {
    if (!a || !b) return false;
    return new Date(a.getFullYear(), a.getMonth(), a.getDate()).getTime() >
           new Date(b.getFullYear(), b.getMonth(), b.getDate()).getTime();
  }

  function formatDateStr(d) {
    if (!d) return '';
    const m = monthNames[d.getMonth()].substring(0, 3);
    const day = String(d.getDate()).padStart(2, '0');
    return `${m} ${day}, ${d.getFullYear()}`;
  }

  class DualDatePicker {
    constructor(target, options = {}) {
      this.target = typeof target === 'string' ? document.querySelector(target) : target;
      if (!this.target) {
        console.error('DualDatePicker: Target element not found:', target);
        return;
      }

      this.options = Object.assign({
        startDate: null,
        endDate: null,
        placeholder: 'Select a date range...',
        todayDate: new Date(),
        maxDate: null,
        disableSunday: false,
        onApply: null,
        onCancel: null
      }, options);

      this.todayDate = this.options.todayDate ? new Date(this.options.todayDate) : new Date();
      this.maxDate = this.options.maxDate ? new Date(this.options.maxDate) : null;
      this.disableSunday = !!this.options.disableSunday;
      // TODO Added By Vishnu 12-10-2026 - Default to null instead of forcing today's date
      this.startDate = this.options.startDate ? new Date(this.options.startDate) : null;
      this.endDate = this.options.endDate ? new Date(this.options.endDate) : null;

      this.leftYear = this.startDate ? this.startDate.getFullYear() : new Date().getFullYear();
      this.leftMonth = this.startDate ? this.startDate.getMonth() : new Date().getMonth();
      this.rightYear = this.leftMonth === 11 ? this.leftYear + 1 : this.leftYear;
      this.rightMonth = (this.leftMonth + 1) % 12;

      this.hoverDate = null;
      this.isSelectingEnd = false;
      this.pickerOpen = false;

      this._initDOM();
      this._bindEvents();
      this._initDropdownMenus();
      this.renderAll();
    }

    _initDOM() {
      // Create Overlay if not already present
      if (!document.getElementById('dpOverlayGlobal')) {
        this.overlay = document.createElement('div');
        this.overlay.id = 'dpOverlayGlobal';
        this.overlay.className = 'dp-overlay';
        document.body.appendChild(this.overlay);
      } else {
        this.overlay = document.getElementById('dpOverlayGlobal');
      }

      // Check if target is input or container wrapper
      if (this.target.tagName === 'INPUT') {
        const wrapper = document.createElement('div');
        wrapper.className = 'date-input-wrapper';
        this.target.parentNode.insertBefore(wrapper, this.target);
        wrapper.appendChild(this.target);
        this.targetWrapper = wrapper;
        this.inputField = this.target;
      } else {
        this.targetWrapper = this.target;
        this.targetWrapper.classList.add('date-input-wrapper');
        this.inputField = this.targetWrapper.querySelector('.date-input-field');

        if (!this.inputField) {
          this.inputField = document.createElement('input');
          this.inputField.type = 'text';
          this.inputField.className = 'date-input-field';
          this.inputField.readOnly = true;
          this.targetWrapper.appendChild(this.inputField);
        }
      }

      this.inputField.placeholder = this.options.placeholder;
      this.inputField.readOnly = true;

      // Add Calendar Icon if missing
      if (!this.targetWrapper.querySelector('.input-icon')) {
        const iconDiv = document.createElement('div');
        iconDiv.className = 'input-icon';
        iconDiv.innerHTML = `<svg viewBox="0 0 24 24"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"></rect><line x1="16" y1="2" x2="16" y2="6"></line><line x1="8" y1="2" x2="8" y2="6"></line><line x1="3" y1="10" x2="21" y2="10"></line></svg>`;
        this.targetWrapper.appendChild(iconDiv);
      }

      // Add Chevron Icon if missing
      this.inputChevron = this.targetWrapper.querySelector('.input-chevron');
      if (!this.inputChevron) {
        this.inputChevron = document.createElement('div');
        this.inputChevron.className = 'input-chevron';
        this.inputChevron.innerHTML = `<svg viewBox="0 0 24 24"><polyline points="6 9 12 15 18 9"></polyline></svg>`;
        this.targetWrapper.appendChild(this.inputChevron);
      }

      // Create Dropdown Card
      this.dropdown = document.createElement('div');
      this.dropdown.className = 'date-picker-dropdown';
      this.dropdown.innerHTML = `
        <div class="date-picker-card">
          <div class="calendars-container">
            <div class="calendar-month left-month">
              <div class="month-header">
                <div class="selectors-group">
                  <div class="dropdown-trigger left-month-btn">
                    <span class="left-month-label">January</span>
                    <svg viewBox="0 0 24 24"><polyline points="6 9 12 15 18 9"></polyline></svg>
                    <div class="dropdown-menu left-month-dropdown"></div>
                  </div>
                  <div class="dropdown-trigger left-year-btn">
                    <span class="left-year-label">2026</span>
                    <svg viewBox="0 0 24 24"><polyline points="6 9 12 15 18 9"></polyline></svg>
                    <div class="dropdown-menu year-menu left-year-dropdown"></div>
                  </div>
                </div>
                <div class="nav-buttons">
                  <button class="nav-btn prev-month-btn" type="button" title="Previous Month">
                    <svg viewBox="0 0 24 24"><polyline points="15 18 9 12 15 6"></polyline></svg>
                  </button>
                  <button class="nav-btn next-month-btn" type="button" title="Next Month">
                    <svg viewBox="0 0 24 24"><polyline points="9 18 15 12 9 6"></polyline></svg>
                  </button>
                </div>
              </div>
              <div class="weekdays-grid">
                <div class="weekday">Mo</div><div class="weekday">Tu</div><div class="weekday">We</div>
                <div class="weekday">Th</div><div class="weekday">Fr</div><div class="weekday">Sat</div><div class="weekday">Su</div>
              </div>
              <div class="days-grid left-days-grid"></div>
            </div>

            <div class="calendar-month right-month">
              <div class="month-header">
                <div class="selectors-group">
                  <div class="dropdown-trigger right-month-btn">
                    <span class="right-month-label">February</span>
                    <svg viewBox="0 0 24 24"><polyline points="6 9 12 15 18 9"></polyline></svg>
                    <div class="dropdown-menu right-month-dropdown"></div>
                  </div>
                  <div class="dropdown-trigger right-year-btn">
                    <span class="right-year-label">2026</span>
                    <svg viewBox="0 0 24 24"><polyline points="6 9 12 15 18 9"></polyline></svg>
                    <div class="dropdown-menu year-menu right-year-dropdown"></div>
                  </div>
                </div>
                <div class="nav-buttons">
                  <button class="nav-btn prev-month-btn" type="button" title="Previous Month">
                    <svg viewBox="0 0 24 24"><polyline points="15 18 9 12 15 6"></polyline></svg>
                  </button>
                  <button class="nav-btn next-month-btn" type="button" title="Next Month">
                    <svg viewBox="0 0 24 24"><polyline points="9 18 15 12 9 6"></polyline></svg>
                  </button>
                </div>
              </div>
              <div class="weekdays-grid">
                <div class="weekday">Mo</div><div class="weekday">Tu</div><div class="weekday">We</div>
                <div class="weekday">Th</div><div class="weekday">Fr</div><div class="weekday">Sat</div><div class="weekday">Su</div>
              </div>
              <div class="days-grid right-days-grid"></div>
            </div>
          </div>

          <div class="date-picker-footer">
            <button class="btn-cancel" type="button">Cancel</button>
            <button class="btn-apply" type="button">Apply</button>
          </div>
        </div>
      `;

      this.targetWrapper.appendChild(this.dropdown);

      // Element References
      this.leftDaysGrid = this.dropdown.querySelector('.left-days-grid');
      this.rightDaysGrid = this.dropdown.querySelector('.right-days-grid');
      this.leftMonthLabel = this.dropdown.querySelector('.left-month-label');
      this.leftYearLabel = this.dropdown.querySelector('.left-year-label');
      this.rightMonthLabel = this.dropdown.querySelector('.right-month-label');
      this.rightYearLabel = this.dropdown.querySelector('.right-year-label');
      this.btnCancel = this.dropdown.querySelector('.btn-cancel');
      this.btnApply = this.dropdown.querySelector('.btn-apply');
    }

    _bindEvents() {
      // Toggle dropdown on input click
      this.inputField.addEventListener('click', (e) => {
        e.stopPropagation();
        this.pickerOpen ? this.close() : this.open();
      });

      // Prevent closing when clicking inside card
      this.dropdown.addEventListener('click', (e) => {
        e.stopPropagation();
      });

      // Overlay click
      this.overlay.addEventListener('click', () => {
        this.close();
      });

      // Nav buttons
      this.dropdown.querySelectorAll('.prev-month-btn').forEach(btn => {
        btn.addEventListener('click', (e) => { e.stopPropagation(); this.navigateMonth(-1); });
      });
      this.dropdown.querySelectorAll('.next-month-btn').forEach(btn => {
        btn.addEventListener('click', (e) => { e.stopPropagation(); this.navigateMonth(1); });
      });

      // Triggers for month/year dropdowns
      this.dropdown.querySelector('.left-month-btn').addEventListener('click', (e) => {
        e.stopPropagation(); this._toggleDropdown('leftMonth');
      });
      this.dropdown.querySelector('.left-year-btn').addEventListener('click', (e) => {
        e.stopPropagation(); this._toggleDropdown('leftYear');
      });
      this.dropdown.querySelector('.right-month-btn').addEventListener('click', (e) => {
        e.stopPropagation(); this._toggleDropdown('rightMonth');
      });
      this.dropdown.querySelector('.right-year-btn').addEventListener('click', (e) => {
        e.stopPropagation(); this._toggleDropdown('rightYear');
      });

      // Footer buttons
      this.btnCancel.addEventListener('click', () => this.handleCancel());
      this.btnApply.addEventListener('click', () => this.handleApply());

      // Global click handler to close internal dropdowns
      document.addEventListener('click', (e) => {
        if (!e.target.closest('.dropdown-trigger')) {
          this._closeAllDropdowns();
        }
      });
    }

    open() {
      this.pickerOpen = true;
      this.dropdown.classList.add('open');
      this.overlay.classList.add('active');
      this.inputField.classList.add('active');
      this.inputChevron.classList.add('open');
    }

    close() {
      this.pickerOpen = false;
      this.dropdown.classList.remove('open');
      this.overlay.classList.remove('active');
      this.inputField.classList.remove('active');
      this.inputChevron.classList.remove('open');
      this._closeAllDropdowns();
    }

    updateInputValue() {
      if (this.startDate && this.endDate) {
        this.inputField.value = `${formatDateStr(this.startDate)} — ${formatDateStr(this.endDate)}`;
      } else if (this.startDate && this.isSelectingEnd && this.hoverDate) {
        let s = this.startDate, e = this.hoverDate;
        if (isDateBefore(e, s)) { const tmp = s; s = e; e = tmp; }
        this.inputField.value = `${formatDateStr(s)} — ${formatDateStr(e)}`;
      } else if (this.startDate) {
        this.inputField.value = `${formatDateStr(this.startDate)} — Select End Date`;
      } else {
        // TODO Added By Vishnu 12-10-2026 - Keep input empty so placeholder is visible
        this.inputField.value = '';
      }
    }

    applyCellClasses(cell, cellDate, effStart, effEnd, col, isOtherMonth) {
      const isStart   = isSameDate(cellDate, effStart);
      const isEnd     = isSameDate(cellDate, effEnd);
      const inRange   = effStart && effEnd && isDateBefore(effStart, cellDate) && isDateBefore(cellDate, effEnd);
      const isToday   = isSameDate(cellDate, this.todayDate);

      cell.className = 'day-cell';
      if (isOtherMonth) cell.classList.add('other-month');

      if (isStart) {
        cell.classList.add('is-start');
        if (effEnd && !isSameDate(effStart, effEnd)) cell.classList.add('has-range-after');
        else cell.classList.add('is-single-selected');
      }
      if (isEnd && !isSameDate(effStart, effEnd)) {
        cell.classList.add('is-end', 'has-range-before');
      }
      if (inRange) {
        cell.classList.add('in-range');
        if (col === 0) cell.classList.add('range-row-start');
        if (col === 6) cell.classList.add('range-row-end');
      }
      if (isToday && !isStart && !isEnd && !inRange) cell.classList.add('is-today');
    }

    updateAllHoverStyles() {
      let activeEnd = this.endDate;
      if (this.isSelectingEnd && this.hoverDate && this.startDate) activeEnd = this.hoverDate;

      let effStart = this.startDate, effEnd = activeEnd;
      if (effStart && effEnd && isDateBefore(effEnd, effStart)) {
        const tmp = effStart; effStart = effEnd; effEnd = tmp;
      }

      this.dropdown.querySelectorAll('.day-cell').forEach(cell => {
        if (cell._cellDate) {
          this.applyCellClasses(cell, cell._cellDate, effStart, effEnd, cell._col, cell._isOtherMonth);
        }
      });
      this.updateInputValue();
    }

    renderGrid(year, month, container) {
      container.innerHTML = '';

      const firstDay   = new Date(year, month, 1);
      const totalDays  = new Date(year, month + 1, 0).getDate();
      const startDow   = (firstDay.getDay() + 6) % 7;
      const prevTotal  = new Date(year, month, 0).getDate();

      let activeEnd = this.endDate;
      if (this.isSelectingEnd && this.hoverDate && this.startDate) activeEnd = this.hoverDate;

      let effStart = this.startDate, effEnd = activeEnd;
      if (effStart && effEnd && isDateBefore(effEnd, effStart)) {
        const tmp = effStart; effStart = effEnd; effEnd = tmp;
      }

      for (let i = 0; i < 42; i++) {
        const cell = document.createElement('div');
        let cellDate, current = true;

        if (i < startDow) {
          cellDate = new Date(year, month - 1, prevTotal - (startDow - i - 1));
          current = false;
        } else if (i < startDow + totalDays) {
          cellDate = new Date(year, month, i - startDow + 1);
        } else {
          cellDate = new Date(year, month + 1, i - (startDow + totalDays) + 1);
          current = false;
        }

        const col = i % 7;
        const isOtherMonth = !current;
        const isSunday = cellDate.getDay() === 0;
        const isDisabled = (this.maxDate && isDateAfter(cellDate, this.maxDate)) || (this.disableSunday && isSunday);

        cell._cellDate = cellDate;
        cell._col = col;
        cell._isOtherMonth = isOtherMonth;

        this.applyCellClasses(cell, cellDate, effStart, effEnd, col, isOtherMonth);
        if (isDisabled) {
          cell.classList.add('disabled');
        }

        const span = document.createElement('span');
        span.className = 'day-number';
        span.textContent = cellDate.getDate();
        cell.appendChild(span);

        cell.addEventListener('click', (e) => {
          e.stopPropagation();
          if (isDisabled) return;
          this.handleDateClick(cellDate);
        });

        cell.addEventListener('mouseenter', () => {
          if (isDisabled) return;
          if (this.isSelectingEnd && this.startDate) {
            this.hoverDate = cellDate;
            this.updateAllHoverStyles();
          }
        });

        container.appendChild(cell);
      }
    }

    renderAll() {
      this.leftMonthLabel.textContent = monthNames[this.leftMonth];
      this.leftYearLabel.textContent = this.leftYear;
      this.rightMonthLabel.textContent = monthNames[this.rightMonth];
      this.rightYearLabel.textContent = this.rightYear;

      this.renderGrid(this.leftYear, this.leftMonth, this.leftDaysGrid);
      this.renderGrid(this.rightYear, this.rightMonth, this.rightDaysGrid);
      this.updateInputValue();
    }

    handleDateClick(d) {
      if (this.maxDate && isDateAfter(d, this.maxDate)) return;
      if (this.disableSunday && d.getDay() === 0) return;
      if (this.startDate && (!this.endDate || this.isSelectingEnd)) {
        if (isSameDate(d, this.startDate)) {
          this.endDate = d;
        } else if (isDateBefore(d, this.startDate)) {
          this.endDate = this.startDate;
          this.startDate = d;
        } else {
          this.endDate = d;
        }
        this.isSelectingEnd = false;
        this.hoverDate = null;
      } else {
        this.startDate = d;
        this.endDate = null;
        this.hoverDate = null;
        this.isSelectingEnd = true;
      }
      this.renderAll();
    }

    navigateMonth(step) {
      this.leftMonth += step;
      if (this.leftMonth > 11) { this.leftMonth = 0; this.leftYear++; }
      else if (this.leftMonth < 0) { this.leftMonth = 11; this.leftYear--; }
      this.rightMonth = this.leftMonth + 1; this.rightYear = this.leftYear;
      if (this.rightMonth > 11) { this.rightMonth = 0; this.rightYear++; }
      this.renderAll();
    }

    _initDropdownMenus() {
      const leftMM = this.dropdown.querySelector('.left-month-dropdown');
      const rightMM = this.dropdown.querySelector('.right-month-dropdown');
      const leftYM = this.dropdown.querySelector('.left-year-dropdown');
      const rightYM = this.dropdown.querySelector('.right-year-dropdown');

      const buildMonths = (menu, side) => {
        menu.innerHTML = '';
        monthNames.forEach((m, idx) => {
          const opt = document.createElement('div');
          opt.className = 'dropdown-option';
          opt.textContent = m.substring(0, 3);
          opt.onclick = (e) => {
            e.stopPropagation();
            if (side === 'left') {
              this.leftMonth = idx;
              this.rightMonth = (this.leftMonth + 1) % 12;
              if (this.rightMonth === 0) this.rightYear = this.leftYear + 1;
            } else {
              this.rightMonth = idx;
            }
            this._closeAllDropdowns();
            this.renderAll();
          };
          menu.appendChild(opt);
        });
      };

      const buildYears = (menu, side) => {
        menu.innerHTML = '';
        for (let y = 2020; y <= 2035; y++) {
          const opt = document.createElement('div');
          opt.className = 'dropdown-option';
          opt.textContent = y;
          opt.onclick = (e) => {
            e.stopPropagation();
            if (side === 'left') {
              this.leftYear = y;
              this.rightYear = this.leftMonth === 11 ? y + 1 : y;
            } else {
              this.rightYear = y;
            }
            this._closeAllDropdowns();
            this.renderAll();
          };
          menu.appendChild(opt);
        }
      };

      if (leftMM) buildMonths(leftMM, 'left');
      if (rightMM) buildMonths(rightMM, 'right');
      if (leftYM) buildYears(leftYM, 'left');
      if (rightYM) buildYears(rightYM, 'right');
    }

    _toggleDropdown(type) {
      const selector = type === 'leftMonth' ? '.left-month-dropdown' :
                       type === 'leftYear' ? '.left-year-dropdown' :
                       type === 'rightMonth' ? '.right-month-dropdown' : '.right-year-dropdown';
      const m = this.dropdown.querySelector(selector);
      if (!m) return;
      const isOpen = m.classList.contains('show');
      this._closeAllDropdowns();
      if (!isOpen) m.classList.add('show');
    }

    _closeAllDropdowns() {
      this.dropdown.querySelectorAll('.dropdown-menu').forEach(m => m.classList.remove('show'));
    }

    handleCancel() {
      this.close();
      if (typeof this.options.onCancel === 'function') {
        this.options.onCancel();
      }
    }

    handleApply() {
      if (this.startDate && !this.endDate) {
        this.endDate = this.startDate;
        this.isSelectingEnd = false;
        this.hoverDate = null;
        this.updateInputValue();
      }
      this.close();
      const val = this.getValue();
      if (typeof this.options.onApply === 'function') {
        this.options.onApply(val.startDate, val.endDate, val.formattedString);
      }
    }

    getValue() {
      return {
        startDate: this.startDate,
        endDate: this.endDate,
        formattedString: this.inputField ? this.inputField.value : ''
      };
    }

    setValue(startDate, endDate) {
      this.startDate = startDate ? new Date(startDate) : null;
      this.endDate = endDate ? new Date(endDate) : null;
      if (this.startDate) {
        this.leftYear = this.startDate.getFullYear();
        this.leftMonth = this.startDate.getMonth();
        this.rightYear = this.leftMonth === 11 ? this.leftYear + 1 : this.leftYear;
        this.rightMonth = (this.leftMonth + 1) % 12;
      }
      this.renderAll();
    }

    clear() {
      this.startDate = null;
      this.endDate = null;
      this.hoverDate = null;
      this.isSelectingEnd = false;
      const today = this.todayDate || new Date();
      this.leftYear = today.getFullYear();
      this.leftMonth = today.getMonth();
      this.rightYear = this.leftMonth === 11 ? this.leftYear + 1 : this.leftYear;
      this.rightMonth = (this.leftMonth + 1) % 12;
      if (this.inputField) {
        this.inputField.value = '';
      }
      this.close();
      this.renderAll();
      if (this.inputField) {
        this.inputField.value = '';
      }
    }
  }

  return DualDatePicker;
}));
