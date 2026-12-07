# Student Task Tracker

Keep every school task in one place.

## About

Student Task Tracker replaces scattered notes with one system. Students list their tasks, break them into subtasks, set due dates and reminders, link each task to a subject, and see what is late, due today or done. Teachers send one task to every student in a subject. Admins manage users, programs, sections, terms, subjects and read the activity log.

The roles are student, teacher and admin, and the backend enforces every permission through the page folder policies, the authorize attributes on the page models and a check of the account on every request.

- **Student**: owns personal tasks with full editing. Tasks from a teacher or the admin are read only except for the student's own plan (status, reminder, estimate, private notes and subtasks). Graded tasks are locked. Students only get class tasks for their own section.
- **Teacher**: has personal tasks and tasks from the admin. A teacher sends tasks only to the classes the admin gave them. A class is one subject in one section, so a teacher with two subjects in a section sees two classes. Teachers manage only their own assignments and events.
- **Admin**: manages users, roles, programs, sections, terms, subjects, teaching loads and the activity log. Admins can send tasks to a class, a whole section, all teachers or one teacher.

The school data is stored in a SQLite file at `backend/data/student_task_tracker.db`, created on the first run. The tables cover the users, the profiles, the programs, the sections, the terms, the subjects, the weekly meetings, the enrollments, the tasks, the subtasks, the events and the activity logs. Dates are stored in UTC and shown in the time zone set by `App:TimeZoneId`.

The JSON API is same origin by default. To call it from another site, list that site in `Cors:AllowedOrigins`.

The app is C# on .NET Razor Pages over SQLite through Entity Framework Core. The backend folder holds the web app, the database and the JSON API. The frontend folder is a Razor class library with the shared tag helpers, the icons, the design tokens, the styles and the scripts. The app listens on `http://0.0.0.0:5080`, and a JSON API sits under `/api` behind the session cookie.

The shared pieces other systems can reuse are the tag helpers (`ui-button`, `ui-field`, `ui-icon`, `ui-page-head`, `ui-section-head`, `ui-table-wrapper`, `ui-empty-state`, `ui-chip`, `ui-modal`, `ui-image-field`, `ui-file-drop`, `ui-file-item`), the `ui-row` Row for same-type children (`justify` defaults to evenly, children expand to fill the parent, a lone child spans the full width, and `wrap` is off by default), the `ui-date-field`, `ui-time-field` and `ui-date-time-field` pickers with their shared popover in `pickers.js` (stored values stay `YYYY-MM-DD`, `HH:mm` and `YYYY-MM-DDTHH:mm`), the `TextFormat.Format` title case rules, the one icon set, the token based styles, the `app.js` behaviors and the backend services.

## Credits

- Author: ryzkeos
- Published: November 28, 2026
- Built with: C#, .NET Razor Pages, Entity Framework Core, SQLite

## Version history

### v0.1 (2026-11-28)

- Added accounts with student, teacher and admin roles.
- Added tasks with subtasks, filters, status, priority, reminders and scores.
- Added subjects, weekly schedule, terms, programs and sections.
- Added events, profile, teacher task assignment and the admin activity log.
- Added the JSON API.

### v0.2 (2026-11-28)

- Replaced native date and time inputs with custom date, time and date-time fields.
- Added the Row component and moved button groups, nav, stat cards and card rows to it.
- Hid native browser controls for date, select, number, search and password inputs.

### v0.3 (2026-11-29)

- Made every button, card and stat row fill its parent width with even spacing, including a lone item on mobile.
- Added search to the subjects page with the filter button at the right of the search field.

### v0.4 (2026-11-29)

- Set the default admin to admin@local.com with admin777.
- Added profile photo upload with the new ui-image-field component.
- Moved the navigation to a side bar that becomes a drawer on small screens.
- Added the npm scripts seed, seed:reset and seed:info for the admin, a full wipe and the demo data.

### v0.5 (2026-11-30)

- Redesigned the login and sign up pages with a split layout, an animated task preview and a themed hero.

### v1.0.0 (2026-11-30)

- Published the Student Task Tracker as a standalone repository.
- Targeted .NET 8 with Entity Framework Core 8.

### v1.1.0 (2026-12-06)

- Turning off a teacher or changing their role now clears their subjects.
- Programs and sections that students still use can no longer be deleted.
- Subjects can be open to one program and year, and students can only enroll in current term subjects they are open to.
- Each task a teacher sends is now saved as a class assignment, so students who enroll late receive the open ones.
- Sending the same class task twice within five minutes is blocked.
- Added the teacher assignments page with progress, edit and cancel.

### v1.1.1 (2026-12-06)

- Kept the default admin as admin@local.com with admin777 for presentations.
- Expanded `npm run seed:info` to 3 programs, 17 subjects open to a program and year, 6 teachers, 40 students, class assignments with progress, personal tasks, 10 events and a fuller activity log.

### v1.2.0 (2026-12-06)

- Added a task page that opens first, with the instructions, the link, the details, the status buttons and the subtasks. The edit form is one click away.
- Teachers can now add instructions and a web link when they assign a task. Editing an assignment updates the link for every student.
- Students can add a link to their own tasks.

### v1.2.1 (2026-12-06)

- Fixed the role select on the users table, which cut the role name down to its first letters.
- Chip text now stays inside its pill.

### v1.2.2 (2026-12-07)

- The profile save now ignores the password form's checks and shows an error when it cannot save, so it no longer fails silently.

### v1.3.0 (2026-12-07)

- Class meetings now belong to a section, so one subject can meet different sections at different times.
- Teachers see the section on every meeting in their schedule and on the dashboard. Students only see meetings for their own section.

### v1.3.1 (2026-12-07)

- Students can no longer type scores on their tasks. A score is shown on a task only when the teacher grades it.

### v1.3.2 (2026-12-07)

- Added a student progress page for each assignment, with who is done, started or waiting, the finish time and the section.
- Teachers grade finished work there. Students see the score on their task page.

### v1.3.3 (2026-12-07)

- Fixed the subject name sitting under the Type field on the edit assignment page. It is now a proper heading above the form.

### v1.3.4 (2026-12-07)

- Moved the subject heading out of the form on the edit assignment page, so the Type label no longer covers it.

### v1.4.0 (2026-12-07)

- Added teaching loads. An admin gives each teacher a subject and section on the subject page, and teachers can only send tasks to those classes. Existing teachers keep their sections from the meetings and enrollments.
- Tasks now have a source: your own, a teacher or an admin. Students and teachers edit their own tasks fully and only plan teacher and admin tasks.
- Admins can send tasks to a class, a section, all teachers or one teacher.
- Students only receive class tasks for their own section. Changing the section, program or year updates class tasks and removes subjects that are no longer open.
- Graded tasks can no longer be reopened, and a top score cannot go below a score already given.
- Teachers can only edit and delete the events they created.
- A section must match its program and year on the sign up and profile pages.
- The API is same origin unless `Cors:AllowedOrigins` is set, and responses carry security headers.

### v1.4.1 (2026-12-07)

- Task lists show your own tasks first, then teacher tasks, then admin tasks.
- Resetting or changing a password signs the account out of its other sessions.
- The profile page now shows your role, and for students the program, year, section and each subject with its teacher. Teachers see their sections, subjects and student counts. Admins see school totals.
- Changing a role now removes class tasks and enrollments that belong to the old role and clears a student's program, year and section. Graded tasks and personal tasks are kept.
- Admins can no longer reset their own password from the users table. They use the profile page.

### v1.5.0 (2026-12-07)

- Teachers and admins can attach PDF or DOCX files when they assign a task, and add or remove files later on the edit page, up to 5 files of 10 MB each.
- Recipients open those files from the task page. Students can upload up to 3 PDF or DOCX files as their answer, and remove them until the task is graded.
- Teachers see each student's answer files on the assignment progress page. Files only open for the people who own the task, the teacher who sent it and admins. PDFs open in the browser, DOCX files download.
- Files are checked for a real PDF or DOCX structure, not only the name. Files are removed from disk when an assignment is cancelled or a user is deleted or changes role.
- Fixed the task list so own tasks come first, then teacher tasks, then admin tasks.
