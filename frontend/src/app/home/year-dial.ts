import { Component, computed, input } from '@angular/core';

const MONTHS = ['Ocak', 'Şubat', 'Mart', 'Nisan', 'Mayıs', 'Haziran', 'Temmuz', 'Ağustos', 'Eylül', 'Ekim', 'Kasım', 'Aralık'];

/** Kaydırdıkça sayaç gibi dönen yıl ve ay göstergesi. */
@Component({
  selector: 'app-year-dial',
  host: { 'aria-hidden': 'true' },
  template: `
    <div class="year">
      @for (d of digits(); track $index) {
        <span class="slot"><span class="reel" [style.transform]="'translateY(' + -d * 10 + '%)'">
          @for (n of numbers; track n) { <span>{{ n }}</span> }
        </span></span>
      }
    </div>
    <div class="slot month" [class.off]="yearOnly()"><span class="reel" [style.transform]="'translateY(' + (-month() * 100) / 12 + '%)'">
      @for (m of months; track m) { <span>{{ m }}</span> }
    </span></div>
  `,
  styles: `
    :host { display: block; color: var(--ink); }
    .year { display: flex; font-size: 4.5rem; font-weight: 700; font-stretch: 112%; letter-spacing: -0.02em; font-variant-numeric: tabular-nums; }
    .slot { display: block; height: 1.1em; line-height: 1.1; overflow: hidden; }
    .month { font-size: 1.5rem; font-weight: 500; color: var(--muted); height: 1.35em; line-height: 1.35; }
    .month { transition: opacity 0.3s; }
    .month.off { opacity: 0; }
    .reel { display: block; transition: transform 0.7s cubic-bezier(0.2, 0.8, 0.2, 1); }
    .reel > span { display: block; }
  `,
})
export class YearDial {
  readonly date = input.required<string>();
  /** Ayı bilinmeyen ya da gösterilmeyen kayıtlarda yalnızca yıl kalır. */
  readonly yearOnly = input(false);
  protected readonly numbers = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9];
  protected readonly months = MONTHS;
  protected readonly digits = computed(() => [...this.date().slice(0, 4)].map(Number));
  protected readonly month = computed(() => Number(this.date().slice(5, 7)) - 1);
}