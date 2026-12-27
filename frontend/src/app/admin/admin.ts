import { DatePipe } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { DEVELOPMENT_LABEL, Development, Entry, JobProject, KIND_LABEL, Kind, Profile, hasProjects, isHosted, years } from '../blog';

type View = 'loading' | 'offline' | 'setup' | 'login' | 'list' | 'form' | 'profile';

const today = () => new Date().toLocaleDateString('sv-SE'); // yyyy-aa-gg

@Component({
  selector: 'app-admin',
  imports: [DatePipe, ReactiveFormsModule, RouterLink],
  templateUrl: './admin.html',
  styleUrl: './admin.css',
})
export class Admin {
  private readonly http = inject(HttpClient);
  private readonly fb = inject(FormBuilder).nonNullable;
  protected readonly kindLabel = KIND_LABEL;
  protected readonly isHosted = isHosted;
  protected readonly years = years;
  protected readonly developmentLabel = DEVELOPMENT_LABEL;

  protected readonly view = signal<View>('loading');
  protected readonly entries = signal<Entry[]>([]);
  protected readonly editing = signal<Entry | null>(null);
  protected readonly confirming = signal<number | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly notice = signal('');

  protected readonly password = this.fb.control('', Validators.required);
  protected readonly form = this.fb.group({
    kind: 'Game' as Kind,
    title: ['', [Validators.required, Validators.maxLength(140)]],
    date: [today(), Validators.required],
    endDate: '',
    subtitle: ['', Validators.maxLength(140)],
    projects: this.fb.array<ReturnType<Admin['projectGroup']>>([]),
    summary: ['', Validators.maxLength(400)],
    body: '',
    tags: ['', Validators.maxLength(200)],
    development: '' as Development | '',
    repoUrl: '',
    source: 'upload' as 'upload' | 'link' | 'none',
    externalUrl: '',
    isPublished: true,
  });
  protected readonly profile = signal<Profile | null>(null);
  protected readonly profileForm = this.fb.group({ about: '', skills: '', gitHubLinks: '' });
  protected readonly cvPicked = signal(false);
  private readonly cvInput = viewChild<ElementRef<HTMLInputElement>>('cv');
  private readonly packageInput = viewChild<ElementRef<HTMLInputElement>>('package');
  private readonly imagesInput = viewChild<ElementRef<HTMLInputElement>>('images');
  private readonly coverInput = viewChild<ElementRef<HTMLInputElement>>('cover');

  constructor() {
    void this.start();
  }

  protected async start() {
    this.view.set('loading');
    try {
      const me = await firstValueFrom(this.http.get<{ authenticated: boolean; needsSetup: boolean }>('/api/auth/me'));
      if (me.needsSetup) this.view.set('setup');
      else if (me.authenticated) await this.showList();
      else this.view.set('login');
    } catch {
      this.view.set('offline');
    }
  }

  protected signIn() {
    const url = this.view() === 'setup' ? '/api/auth/setup' : '/api/auth/login';
    return this.run(async () => {
      await firstValueFrom(this.http.post(url, { password: this.password.value }));
      this.password.reset();
      await this.showList();
    });
  }

  protected signOut() {
    return this.run(async () => {
      await firstValueFrom(this.http.post('/api/auth/logout', null));
      this.notice.set('');
      this.view.set('login');
    });
  }

  protected async showList() {
    this.entries.set(await firstValueFrom(this.http.get<Entry[]>('/api/admin/entries')));
    this.error.set('');
    this.confirming.set(null);
    this.view.set('list');
  }

  protected listsProjects() {
    return hasProjects(this.form.controls.kind.value);
  }

  protected launches() {
    return ['Game', 'Project'].includes(this.form.controls.kind.value);
  }

  protected addProject(p?: JobProject) {
    this.form.controls.projects.push(this.projectGroup(p));
  }

  private projectGroup(p?: JobProject) {
    return this.fb.group({
      title: [p?.title ?? '', [Validators.required, Validators.maxLength(140)]],
      technologies: [p?.technologies.replaceAll(',', ', ') ?? '', Validators.maxLength(300)],
      repoUrl: p?.repoUrl ?? '',
      description: p?.description ?? '',
    });
  }

  protected openProfile() {
    return this.run(async () => {
      this.showProfile(await firstValueFrom(this.http.get<Profile>('/api/profile')));
      this.notice.set('');
      this.view.set('profile');
      scrollTo(0, 0);
    });
  }

  private showProfile(p: Profile) {
    this.profile.set(p);
    this.cvPicked.set(false);
    this.profileForm.setValue({ about: p.about, skills: p.skills, gitHubLinks: p.gitHubLinks.join('\n') });
  }

  protected saveProfile() {
    return this.run(async () => {
      const cv = this.cvInput()?.nativeElement.files?.[0];
      await firstValueFrom(this.http.put<Profile>('/api/admin/profile', this.profileForm.getRawValue()));
      if (cv) {
        const data = new FormData();
        data.append('file', cv);
        await firstValueFrom(this.http.post<Profile>('/api/admin/profile/cv', data));
      }
      await this.showList();
      this.notice.set('Hakkımda, yetkinlik, CV ve GitHub bilgileri kaydedildi.');
    });
  }

  protected removeImage(url: string) {
    return this.run(async () => {
      const id = this.editing()!.id;
      this.editing.set(await firstValueFrom(this.http.delete<Entry>(`/api/admin/entries/${id}/images`, { params: { url } })));
    });
  }

  /** Önce henüz kaydedilmemiş seçimi geri alır; seçim yoksa sitedeki CV'yi siler. */
  protected removeCv() {
    if (this.cvPicked()) {
      this.cvInput()!.nativeElement.value = '';
      this.cvPicked.set(false);
      return;
    }
    void this.run(async () => {
      const p = await firstValueFrom(this.http.delete<Profile>('/api/admin/profile/cv'));
      this.profile.set(p);
    });
  }

  protected cancel() {
    return this.run(() => this.showList());
  }

  protected edit(entry: Entry | null) {
    this.editing.set(entry);
    this.error.set('');
    this.notice.set('');
    const external = entry?.launchUrl && !isHosted(entry.launchUrl) ? entry.launchUrl : '';
    this.form.controls.projects.clear();
    entry?.projects.forEach((p) => this.addProject(p));
    this.form.patchValue({
      endDate: entry?.endDate ?? '',
      subtitle: entry?.subtitle ?? '',
      kind: entry?.kind ?? 'Game',
      title: entry?.title ?? '',
      date: entry?.date ?? today(),
      summary: entry?.summary ?? '',
      body: entry?.body ?? '',
      tags: entry?.tags.replaceAll(',', ', ') ?? '',
      development: entry?.development ?? '',
      repoUrl: entry?.repoUrl ?? '',
      source: external ? 'link' : entry && !entry.launchUrl ? 'none' : 'upload',
      externalUrl: external,
      isPublished: entry?.isPublished ?? true,
    });
    this.view.set('form');
    scrollTo(0, 0);
  }

  protected save() {
    return this.run(async () => {
      const { source, externalUrl, ...fields } = this.form.getRawValue();
      const launches = this.launches();
      const link = launches && source === 'link' ? externalUrl.trim() : '';
      const file = launches && source === 'upload' ? this.packageInput()?.nativeElement.files?.[0] : undefined;
      const images = [...(this.imagesInput()?.nativeElement.files ?? [])];
      const cover = this.coverInput()?.nativeElement.files?.[0];

      if (!this.listsProjects()) this.form.controls.projects.clear();
      if (this.form.invalid) throw new Error('Başlık, tarih ve proje adı alanlarını doldurun.');
      if (launches && source === 'link' && !link) throw new Error('Açılacak adresi yazın.');
      if (launches && fields.isPublished && source === 'upload' && !file && !isHosted(this.editing()?.launchUrl ?? null))
        throw new Error('Yayınlamak için oyun ya da proje dosyasını seçin.');

      const id = this.editing()?.id;
      // Dosyası henüz olmayan kayıt, yükleme bitene kadar taslak kalır.
      const holdBack = !!file && fields.isPublished && !isHosted(this.editing()?.launchUrl ?? null);
      const body = { ...fields, endDate: fields.endDate || null, development: fields.development || null, externalUrl: link };
      const first = holdBack ? { ...body, isPublished: false } : body;
      let saved = await firstValueFrom(
        id ? this.http.put<Entry>(`/api/admin/entries/${id}`, first) : this.http.post<Entry>('/api/admin/entries', first),
      );
      // Yükleme başarısız olursa yeniden kaydetmek ikinci bir kayıt açmaz.
      this.editing.set(saved);
      if (file) this.editing.set(await this.upload(saved.id, 'package', file));
      if (cover) this.editing.set(await this.upload(saved.id, 'cover', cover));
      if (images.length) {
        const data = new FormData();
        images.forEach((image) => data.append('files', image));
        this.editing.set(await firstValueFrom(this.http.post<Entry>(`/api/admin/entries/${saved.id}/images`, data)));
        this.imagesInput()!.nativeElement.value = '';
      }
      if (holdBack) saved = await firstValueFrom(this.http.put<Entry>(`/api/admin/entries/${saved.id}`, body));

      await this.showList();
      this.notice.set(`"${saved.title}" ${saved.isPublished ? 'yayında' : 'taslak olarak kaydedildi'}.`);
    });
  }

  protected remove(entry: Entry) {
    return this.run(async () => {
      await firstValueFrom(this.http.delete(`/api/admin/entries/${entry.id}`));
      await this.showList();
      this.notice.set(`"${entry.title}" silindi.`);
    });
  }

  private upload(id: number, what: 'package' | 'cover', file: File) {
    const data = new FormData();
    data.append('file', file);
    return firstValueFrom(this.http.post<Entry>(`/api/admin/entries/${id}/${what}`, data));
  }

  private async run(action: () => Promise<void>) {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    try {
      await action();
    } catch (e) {
      if (!(e instanceof HttpErrorResponse)) this.error.set((e as Error).message);
      else if (e.status === 401 && this.view() !== 'login') {
        this.view.set('login');
        this.error.set('Oturum süresi doldu. Yeniden giriş yapın.');
      } else if (e.status === 429) this.error.set('Çok fazla deneme yapıldı. Bir dakika sonra yeniden deneyin.');
      else if (e.status === 413) this.error.set('Dosya çok büyük. En fazla 300 MB yükleyebilirsiniz.');
      else if (e.status === 404 && this.view() === 'setup')
        this.error.set('Yayındaki sitede ilk parola sunucudaki Admin:Password ayarıyla belirlenir.');
      else this.error.set(e.error?.message ?? 'İşlem tamamlanamadı. Sunucu bağlantısını kontrol edip yeniden deneyin.');
    } finally {
      this.busy.set(false);
    }
  }
}