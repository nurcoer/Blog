namespace NurBlog.Api.Models;

public enum EntryKind { Post, Game, Project, Job, School, Course, Bootcamp, Event }

public static class EntryKinds
{
    /// <summary>Kendi proje listesi ve bitiş tarihi olabilen türler.</summary>
    public static bool HasProjects(this EntryKind kind) => kind is EntryKind.Job or EntryKind.Course or EntryKind.Bootcamp;
}
