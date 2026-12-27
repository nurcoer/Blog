import { DatePipe } from '@angular/common';
import { Component, DestroyRef, ElementRef, afterNextRender, afterRenderEffect, computed, inject, signal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Blog, DEVELOPMENT_LABEL, EntrySummary, KIND_LABEL, Kind, isHosted, splitList, years } from '../blog';
import { Gallery } from '../gallery';
import { YearDial } from './year-dial';

const ALL = 'Tümü';

/** Bir yılın içinde başlıklar bu sırayla gelir. */
const SECTIONS: { filter: string; heading: string; kinds: Kind[] }[] = [
  { filter: 'Firmalar', heading: 'İş deneyimi', kinds: ['Job'] },
  { filter: 'Eğitim', heading: 'Eğitim', kinds: ['School'] },
  { filter: 'Kurslar', heading: 'Kurslar', kinds: ['Course', 'Bootcamp'] },
  { filter: 'Etkinlikler', heading: 'Etkinlikler', kinds: ['Event'] },
  { filter: 'Oyunlar', heading: 'Oyunlar', kinds: ['Game'] },
  { filter: 'Projeler', heading: 'Projeler', kinds: ['Project'] },
  { filter: 'Yazılar', heading: 'Yazılar', kinds: ['Post'] },
];

/** Çizelgedeki tek durak: bir yılın tek başlığı ve altındaki kayıtlar. */
interface Group {
  key: string;
  heading: string;
  /** Süren işlerde boştur; yılları kaydın kendisinde yazar. */
  year: string;
  items: EntrySummary[];
}

const isOngoing = (e: EntrySummary) => e.kind === 'Job' && !e.endDate;
/** Çizginin ucu ekranın bu oranında durur; ulaştığı kayıt açılır. */
const TIP = 0.72;

@Component({
  selector: 'app-home',
  imports: [DatePipe, RouterLink, YearDial, Gallery],
  templateUrl: './home.html',
  styleUrl: './home.css',
})
export class Home {
  protected readonly blog = inject(Blog);
  protected readonly kindLabel = KIND_LABEL;
  protected readonly isHosted = isHosted;
  protected readonly years = years;
  protected readonly developmentLabel = DEVELOPMENT_LABEL;
  protected readonly tags = splitList;

  protected readonly filter = signal<string>(ALL);
  protected readonly filters = computed(() => {
    const all = this.blog.entries() ?? [];
    const counts = SECTIONS.map(({ filter, kinds }) => ({ label: filter, count: all.filter((e) => kinds.includes(e.kind)).length }));
    return [{ label: ALL, count: all.length }, ...counts.filter((c) => c.count > 0)];
  });

  protected readonly groups = computed<Group[]>(() => {
    const kinds = SECTIONS.find((s) => s.filter === this.filter())?.kinds;
    const shown = (this.blog.entries() ?? []).filter((e) => !kinds || kinds.includes(e.kind));

    // Çıkış tarihi olmayan firma, başladığı yıl ne olursa olsun en üstte durur.
    const ongoing = shown.filter(isOngoing);
    const past = shown.filter((e) => !isOngoing(e));
    const groups: Group[] = ongoing.length
      ? [{ key: 'ongoing', heading: 'Şu an çalıştığım firma', year: '', items: ongoing }]
      : [];
    for (const year of [...new Set(past.map((e) => e.date.slice(0, 4)))]) {
      for (const { heading, kinds } of SECTIONS) {
        const items = past.filter((e) => e.date.startsWith(year) && kinds.includes(e.kind));
        if (items.length) groups.push({ key: year + heading, heading, year, items });
      }
    }
    return groups;
  });
  /** "Backend: C#, SQL Server" satırlarını gruplara ayırır. */
  protected readonly skills = computed(() =>
    (this.blog.profile()?.skills ?? '').split('\n').filter(Boolean).map((line) => {
      const colon = line.indexOf(':');
      return { group: line.slice(0, Math.max(colon, 0)).trim(), items: splitList(line.slice(colon + 1)) };
    }),
  );
  protected readonly gitHub = computed(() =>
    (this.blog.profile()?.gitHubLinks ?? []).map((url) => ({ url, label: url.replace(/^https:\/\/(www\.)?/, '').replace(/\/$/, '') })),
  );

  private readonly reached = signal(0);
  /** Soldaki sayaç. Süren iş bugüne ait olduğu için içinde bulunulan yılı gösterir. */
  protected readonly dial = computed(() => {
    const items = this.groups().flatMap((g) => g.items);
    const e = items[Math.min(this.reached(), items.length - 1)];
    if (!e) return null;
    return isOngoing(e)
      ? { date: `${new Date().getFullYear()}-01-01`, yearOnly: true }
      : { date: e.date, yearOnly: !!years(e) };
  });
  private readonly track = viewChild<ElementRef<HTMLElement>>('track');

  constructor() {
    this.blog.load();
    this.blog.loadProfile();

    let frame = 0;
    const schedule = () => {
      frame ||= requestAnimationFrame(() => {
        frame = 0;
        this.draw();
      });
    };
    afterNextRender(() => {
      addEventListener('scroll', schedule, { passive: true });
      addEventListener('resize', schedule);
    });
    afterRenderEffect(() => {
      this.groups();
      this.track();
      schedule();
    });
    inject(DestroyRef).onDestroy(() => {
      cancelAnimationFrame(frame);
      removeEventListener('scroll', schedule);
      removeEventListener('resize', schedule);
    });
  }

  /** Kapağı olmayan yazı ve etkinlikler ile kariyer kayıtları liste satırı olarak gösterilir. */
  protected showsCover(e: EntrySummary) {
    return e.kind === 'Game' || e.kind === 'Project' || ((e.kind === 'Post' || e.kind === 'Event') && this.images(e).length > 0);
  }

  protected images(e: EntrySummary) {
    return e.coverUrl ? [e.coverUrl, ...e.images] : e.images;
  }

  /** Satırda başlığın yanındaki dönem; grup başlığındaki yılı yinelemez. */
  protected period(e: EntrySummary, group: Group) {
    const text = years(e);
    return text === group.year ? '' : text;
  }
  /** Çizgiyi kaydırma konumuna kadar uzatır ve ucun geçtiği kayıtları açar. */
  private draw() {
    const track = this.track()?.nativeElement;
    if (!track) return;
    const box = track.getBoundingClientRect();
    // İlk kayıt, ekran kısa olsa da kaydırmayı beklemeden açılır.
    const firstItem = track.querySelector('.item');
    const first = firstItem ? firstItem.getBoundingClientRect().top - box.top + 24 : 0;
    const atEnd = innerHeight + scrollY >= document.documentElement.scrollHeight - 4;
    const tip = atEnd ? box.height : Math.min(box.height, Math.max(first, innerHeight * TIP - box.top));
    track.style.setProperty('--tip', `${tip}px`);

    let current = 0;
    track.querySelectorAll<HTMLElement>('.stop').forEach((el) => {
      if (atEnd || el.getBoundingClientRect().top - box.top <= tip) el.classList.add('open');
    });
    track.querySelectorAll<HTMLElement>('.item').forEach((el, i) => {
      const top = el.getBoundingClientRect().top;
      if (atEnd || top - box.top <= tip) el.classList.add('open');
      if (top <= innerHeight * 0.45) current = i;
    });
    this.reached.set(current);
  }
}