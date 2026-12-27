import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export type Kind = 'Post' | 'Game' | 'Project' | 'Job' | 'School' | 'Course' | 'Bootcamp' | 'Event';

export type Development = 'Own' | 'AiAssisted';

export const DEVELOPMENT_LABEL: Record<Development, string> = {
  Own: 'Kendi projem',
  AiAssisted: 'Yapay zekâ destekli geliştirme',
};

export interface EntrySummary {
  id: number;
  slug: string;
  title: string;
  summary: string;
  kind: Kind;
  date: string;
  endDate: string | null;
  subtitle: string;
  tags: string;
  /** Yalnızca oyun ve projelerde; belirtilmemişse boş. */
  development: Development | null;
  /** Herkese açık GitHub deposu. */
  repoUrl: string | null;
  launchUrl: string | null;
  coverUrl: string | null;
  /** Kapaktan sonraki ek görseller. */
  images: string[];
  hasBody: boolean;
  /** Proje adları; içerikleri detay sayfasındadır. */
  projects: { title: string; repoUrl: string | null }[];
}

export interface Entry extends Omit<EntrySummary, 'hasBody' | 'projects'> {
  body: string;
  isPublished: boolean;
  projects: JobProject[];
}

export interface JobProject {
  title: string;
  technologies: string;
  repoUrl: string | null;
  description: string;
}

export interface Profile {
  about: string;
  skills: string;
  gitHubLinks: string[];
  hasCv: boolean;
}

export const KIND_LABEL: Record<Kind, string> = {
  Game: 'Oyun',
  Project: 'Proje',
  Post: 'Yazı',
  Job: 'İş deneyimi',
  School: 'Eğitim',
  Course: 'Kurs',
  Bootcamp: 'Bootcamp',
  Event: 'Etkinlik',
};

/** Kendi proje listesi ve bitiş tarihi olabilen türler. */
export const hasProjects = (kind: Kind) => kind === 'Job' || kind === 'Course' || kind === 'Bootcamp';

/** Firma, okul, kurs ve etkinliklerde gün yerine yıl gösterilir; diğer türlerde boştur. */
export function years(e: Pick<EntrySummary, 'kind' | 'date' | 'endDate'>): string {
  const start = e.date.slice(0, 4);
  if (e.kind === 'School') return `Mezuniyet: ${start}`;
  if (e.kind === 'Event') return start;
  if (!hasProjects(e.kind)) return '';
  if (!e.endDate) return e.kind === 'Job' ? `${start} – devam ediyor` : start;
  const end = e.endDate.slice(0, 4);
  return start === end ? start : `${start} – ${end}`;
}

export const splitList = (value: string) => value.split(',').map((x) => x.trim()).filter(Boolean);

/** Blog içinde yüklü paketler görüntüleyicide, diğer adresler yeni sekmede açılır. */
export const isHosted = (url: string | null): url is string => !!url?.startsWith('/content/');

@Injectable({ providedIn: 'root' })
export class Blog {
  private http = inject(HttpClient);

  /** Bellekte kalır; bir oyundan dönünce çizelge kaldığı yerde açılır. */
  readonly entries = signal<EntrySummary[] | null>(null);
  readonly profile = signal<Profile | null>(null);
  readonly failed = signal(false);

  async load() {
    this.failed.set(false);
    try {
      this.entries.set(await firstValueFrom(this.http.get<EntrySummary[]>('/api/entries')));
    } catch {
      this.failed.set(this.entries() === null);
    }
  }

  /** Çizelgeden bağımsızdır; gelmezse yalnızca o bölümler görünmez. */
  async loadProfile() {
    try {
      this.profile.set(await firstValueFrom(this.http.get<Profile>('/api/profile')));
    } catch {
      /* Çizelge yine de kullanılabilir. */
    }
  }

  get(slug: string) {
    return firstValueFrom(this.http.get<Entry>(`/api/entries/${encodeURIComponent(slug)}`));
  }
}