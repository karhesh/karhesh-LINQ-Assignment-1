using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);


// Q01
Console.WriteLine("=== Q01 ===");
var today = new DateTime(2026, 3, 15);
var admitted = db.StudentList
        .Where(student => student.AdmissionDate.Year == 2025)
        .Where(student => student.User.LastLoginAtUtc == null
                || student.User.LastLoginAtUtc < today.AddDays(-30))
        .OrderBy(student => student.User.LastLoginAtUtc);

foreach (var item in admitted.Take(9))
{
    Console.WriteLine($"{item.StudentNumber}   {item.User.FirstName} {item.User.LastName}  last login: {item.User.LastLoginAtUtc?.ToString("yyyy-MM-dd") ?? "never"}");
}

Console.WriteLine("-- Q01 (query syntax) --");
var admittedQuery =
    from student in db.StudentList
    where student.AdmissionDate.Year == 2025
        && (student.User.LastLoginAtUtc == null
        || student.User.LastLoginAtUtc < today.AddDays(-30))
    orderby student.User.LastLoginAtUtc
    select student;

foreach (var item in admittedQuery.Take(9))
{
    Console.WriteLine($"{item.StudentNumber}   {item.User.FirstName} {item.User.LastName}  last login: {item.User.LastLoginAtUtc?.ToString("yyyy-MM-dd") ?? "never"}");
}

// Q02
Console.WriteLine("\n=== Q02 ===");
// Method syntax
var courseLesson = db.CourseList
    .Where(course => course.Code == "CS101")
    .SelectMany(course => course.Modules)
    .OrderBy(module => module.SortOrder)
    .Take(1)
    .SelectMany(module => module.Lessons)
    .OrderBy(lesson => lesson.SortOrder)
    .Select(lesson => new
    {
        lesson.SortOrder,
        lesson.Title,
        Minutes = lesson.EstimatedMinutes ?? 0
    })
    .ToList();

foreach (var item in courseLesson)
{
    Console.WriteLine($"{item.SortOrder}. {item.Title} ({item.Minutes} min)");
}
Console.WriteLine($"Total: {courseLesson.Sum(lesson => lesson.Minutes)} min");

// Query syntax
Console.WriteLine("-- Q02 (query syntax) --");
var courseLessonQuery =
    (from course in db.CourseList
     where course.Code == "CS101"
     from module in course.Modules
     where module.SortOrder == 1
     from lesson in module.Lessons
     orderby lesson.SortOrder
     select new
     {
         lesson.SortOrder,
         lesson.Title,
         Minutes = lesson.EstimatedMinutes ?? 0
     }).ToList();

var totalMinutesQuery = courseLessonQuery.Sum(lesson => lesson.Minutes);

foreach (var item in courseLessonQuery)
{
    Console.WriteLine($"{item.SortOrder}. {item.Title} ({item.Minutes} min)");
}
Console.WriteLine($"Total: {totalMinutesQuery} min");


// Q03
Console.WriteLine("\n=== Q03 ===");
var registrar = db.SectionList
        .Where(section => section.Term.TermCode == "2026-SPRING")
        .Where(section => section.Enrollments.Count == 0)
        .Select(section => new
        {
            section.SectionCode,
            section.Capacity,
            CourseTitle = section.Course.Title
        });

foreach (var item in registrar)
{
    Console.WriteLine($"{item.SectionCode}  {item.CourseTitle}  (capacity {item.Capacity})");
}

// Q04
Console.WriteLine("\n=== Q04 ===");
var hrManager = db.InstructorList
        .Where(instructor => instructor.Department.Code == "SE")
        .Select(instructor => new
        {
            instructor.HireDate,
            instructor.AcademicTitle,
            instructor.User.FirstName,
            instructor.User.LastName
        })
        .OrderBy(instructor => instructor.HireDate)
        .Take(5);
foreach (var item in hrManager)
{
    Console.WriteLine($"{item.HireDate:yyyy-MM-dd}  {item.FirstName} {item.LastName}, {item.AcademicTitle}");
}

// Q05
Console.WriteLine("\n=== Q05 ===");
var studentApp = db.EnrollmentList
        .Where(enrollment => enrollment.Student.StudentNumber == "S202500108"
            && enrollment.Section.Term.TermCode == "2026-SPRING"
            && enrollment.EnrollmentStatus.Code == "ENROLLED")
        .SelectMany(enrollment => enrollment.Section.MeetingSlots,
        (enrollment, slot) => new
        {
            slot.DayCode,
            slot.StartTime,
            slot.EndTime,
            CourseCode = enrollment.Section.Course.Code,
            CourseTitle = enrollment.Section.Course.Title,
            enrollment.Section.Location
        })
        .OrderBy(meeting => "SMTWRF".IndexOf(meeting.DayCode))
        .ThenBy(meeting => meeting.StartTime);

foreach (var item in studentApp)
{
    Console.WriteLine($"{item.DayCode} {item.StartTime:HH:mm}-{item.EndTime:HH:mm}  {item.CourseCode} {item.CourseTitle}  @ {item.Location}");
}

// Q06
Console.WriteLine("\n=== Q06 ===");
var instr = db.SectionInstructorList
        .Where(instructor => instructor.Instructor.EmployeeNumber == "EMP-2015-1000"
        && instructor.Section.Term.TermCode == "2026-SPRING")
        .Select(instructor => instructor.Section)
        .Select(section => new
        {
            section.SectionCode,
            Enrolled = section.Enrollments.Count(enrollment =>
            enrollment.EnrollmentStatus.Code == "ENROLLED"),
            section.Capacity,
            Waitlist = section.Enrollments.Count(enrollment =>
            enrollment.EnrollmentStatus.Code == "WAITLIST")
        })
        .Select(section => new
        {
            section.SectionCode,
            section.Enrolled,
            section.Capacity,
            FillPercentage = section.Capacity == 0 ? 0.0 : (double)section.Enrolled
            / section.Capacity * 100,
            section.Waitlist
        })
        .OrderByDescending(section => section.FillPercentage)
        .ThenBy(section => section.SectionCode);

foreach (var item in instr)
{
    Console.WriteLine($"{item.SectionCode}  {item.Enrolled}/{item.Capacity} ({item.FillPercentage:F0}%)  waitlist {item.Waitlist}");
}

// Q07
Console.WriteLine("\n=== Q07 ===");
var cfo = db.PaymentMethodList
        .Select(method => new
        {
            method.Name,
            TotalCollected = method.Payments.Sum(payment => payment.Amount),
            LargestPayment = method.Payments.Any() ? method.Payments.Max(payment =>
            payment.Amount) : 0m
        })
        .OrderByDescending(method => method.TotalCollected);

foreach (var item in cfo)
{
    Console.WriteLine($"{item.Name}  {item.TotalCollected:N0} EGP  largest {item.LargestPayment:N0}");
}

// Q08
Console.WriteLine("\n=== Q08 ===");
var schedule = db.InstructorList
    .Where(instructor => !instructor.SectionAssignments.Any(assignment =>
    assignment.Section.Term.TermCode == "2026-SPRING"))
    .Select(instructor => new
    {
        DepartmentCode = instructor.Department.Code,
        instructor.User.FirstName,
        instructor.User.LastName,
        instructor.AcademicTitle
    });
foreach (var item in schedule)
{
    Console.WriteLine($"{item.DepartmentCode}  {item.FirstName} {item.LastName} ({item.AcademicTitle})");
}

// Q09
Console.WriteLine("\n=== Q09 ===");
var search = db.CourseList
        .Where(course => course.Title.Contains("data",
        StringComparison.OrdinalIgnoreCase))
        .Cast<object>()
        .Concat(db.ProgramList.Where(program => program.Name.Contains("data",
        StringComparison.OrdinalIgnoreCase))
        .Cast<object>())
        .Concat(db.DepartmentList.Where(department => department.Name.Contains(
            "data", StringComparison.OrdinalIgnoreCase
        ))
        .Cast<object>())
        .ToList();

var tab = search.OfType<Course>();

Console.WriteLine($"{search.Count} results; Courses tab:");
foreach (var item in tab)
{
    Console.WriteLine($"{item.Code} {item.Title}");
}

// Q10
Console.WriteLine("\n=== Q10 ===");
var promote = db.SectionList
        .Where(section => section.Term.TermCode == "2026-SPRING"
        && section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus
        .Code == "ENROLLED") < section.Capacity)
        .Select(section => new
        {
            section.SectionCode,
            NextWaitList = section.Enrollments.Where(enrollment => enrollment
            .EnrollmentStatus.Code == "WAITLIST")
        .OrderBy(enrollment => enrollment.WaitlistPosition)
        .FirstOrDefault()
        })
        .Where(section => section.NextWaitList != null);

foreach (var item in promote)
{
    Console.WriteLine($"{item.SectionCode}: promote {item.NextWaitList!.Student.StudentNumber} (waitlist #{item.NextWaitList.WaitlistPosition})");
}

// Q11
Console.WriteLine("\n=== Q11 ===");
var pageSize = 10;
var pageNumber = 2;
var roster = db.EnrollmentList
        .Where(enrollment => enrollment.Section.SectionCode == "CS101-T6-S1"
        && enrollment.EnrollmentStatus.Code == "ENROLLED")
        .OrderBy(enrollment => enrollment.Student.User.LastName)
        .ThenBy(enrollment => enrollment.Student.User.FirstName)
        .Skip((pageNumber - 1) * pageSize)
        .Take(pageSize)
        .Select(enrollment => $"{enrollment.Student.User.LastName}, {enrollment.Student.User.FirstName}");
Console.WriteLine(string.Join(" | ", roster));

// Q12
Console.WriteLine("\n=== Q12 ===");
var invoice = db.InvoiceList
        .Where(invoice => invoice.InvoiceNumber == "INV-2026-SPRING-S202100014")
        .Select(invoice => new
        {
            Lines = invoice.Items.Select(item => new
            {
                item.Description,
                Amount = item.LineAmount ?? (item.Quantity * item.UnitPrice)
            }),
            invoice.TotalAmount,
            invoice.PaidAmount,
            Remaining = invoice.TotalAmount - invoice.PaidAmount
        })
        .SingleOrDefault();
if (invoice != null)
{
    foreach (var item in invoice.Lines)
    {
        Console.WriteLine($"{item.Description,-30} {item.Amount,8}");
    }
    Console.WriteLine($"Total {invoice.TotalAmount}  Paid {invoice.PaidAmount}  Remaining {invoice.Remaining}");
}

// Q13
Console.WriteLine("\n=== Q13 ===");
var unpaid = db.InvoiceList
        .Where(invoice => invoice.PaidAmount < invoice.TotalAmount)
        .Select(invoice => invoice.Student.User.Email)
        .Distinct()
        .OrderBy(email => email)
        .Chunk(100);

foreach (var item in unpaid)
{
    Console.WriteLine($"batch of {item.Length}: {item.First()} .. {item.Last()}");
}

// Q14
Console.WriteLine("\n=== Q14 ===");
var targetStudent = db.StudentList
        .Single(student => student.StudentNumber == "S202400059");

var program = targetStudent.Memberships
        .First(membership => membership.IsActive)
        .Program;

var passed = targetStudent.Enrollments
        .Where(enrollment => enrollment.EnrollmentStatus.Code == "COMPLETED"
            && enrollment.FinalScore != null)
        .ToList();

var canRegister = program.ProgramCourses
        .Select(programCourse => programCourse.Course)
        .Where(course => course.IsActive)
        .Where(course => !passed.Any(enrollment => enrollment.Section.CourseId == course.Id))
        .Where(course => course.Prerequisites.All(prereq =>
            passed.Any(enrollment => enrollment.Section.CourseId == prereq.PrerequisiteCourseId
                && enrollment.FinalScore >= prereq.MinimumGradePercent)))
        .OrderBy(course => course.Code)
        .Select(course => course.Code);

Console.WriteLine($"{program.Code}, passed {passed.Count} courses");
Console.WriteLine(string.Join(", ", canRegister));

// Q15
Console.WriteLine("\n=== Q15 ===");
var probation = db.StudentList
        .Where(student => student.CurrentGpa < 2.0m)
        .SelectMany(student => student.Enrollments
            .Where(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING"
                && enrollment.EnrollmentStatus.Code == "ENROLLED"
                && enrollment.AttendanceRecords.Any(record => record.AttendanceStatus.Code == "ABSENT"))
            .Select(enrollment => new
            {
                student.StudentNumber,
                Gpa = student.CurrentGpa,
                CourseCode = enrollment.Section.Course.Code
            }));

foreach (var item in probation)
{
    Console.WriteLine($"{item.StudentNumber}  {item.Gpa:F2}  {item.CourseCode}");
}

// Q16
Console.WriteLine("\n=== Q16 ===");
var perfect = db.EnrollmentList
        .Where(enrollment => enrollment.Section.Term.TermCode == "2025-SPRING"
            && enrollment.AttendanceRecords.Any()
            && enrollment.AttendanceRecords.Count == enrollment.Section.AttendanceSessions.Count
            && enrollment.AttendanceRecords.All(record =>
                record.AttendanceStatus.CountsAsPresent
                && record.AttendanceStatus.Code != "LATE"
                && record.MinutesLate == 0))
        .Select(enrollment => new
        {
            enrollment.Student.StudentNumber,
            CourseCode = enrollment.Section.Course.Code,
            Sessions = enrollment.AttendanceRecords.Count
        });

foreach (var item in perfect)
{
    Console.WriteLine($"{item.StudentNumber}  {item.CourseCode}  ({item.Sessions} sessions)");
}

// Q17
Console.WriteLine("\n=== Q17 ===");
var atRisk = db.StudentList
        .Where(student => student.CurrentGpa < 2.0m
            && student.Enrollments.Any(enrollment =>
                enrollment.Section.Term.TermCode == "2026-SPRING"
                && enrollment.EnrollmentStatus.Code == "ENROLLED"))
        .Select(student => new
        {
            student.StudentNumber,
            Gpa = student.CurrentGpa,
            Debt = student.Invoices.Sum(invoice => invoice.TotalAmount - invoice.PaidAmount)
        })
        .Where(student => student.Debt > 0)
        .OrderBy(student => student.Gpa)
        .ThenByDescending(student => student.Debt);

foreach (var item in atRisk)
{
    Console.WriteLine($"{item.StudentNumber}  GPA {item.Gpa:F2}  owes {item.Debt}");
}

// Q18
Console.WriteLine("\n=== Q18 ===");
var hardest = db.EnrollmentList
        .Where(enrollment => enrollment.Section.Term.TermCode == "2025-SPRING"
            && enrollment.FinalScore != null)
        .GroupBy(enrollment => enrollment.Section.Course.Code)
        .Select(group => new
        {
            CourseCode = group.Key,
            Avg = group.Average(enrollment => enrollment.FinalScore!.Value),
            Min = group.Min(enrollment => enrollment.FinalScore!.Value),
            Max = group.Max(enrollment => enrollment.FinalScore!.Value)
        })
        .OrderBy(course => course.Avg)
        .Take(5);

foreach (var item in hardest)
{
    Console.WriteLine($"{item.CourseCode}  avg {item.Avg:F2}  min {item.Min:F2}  max {item.Max:F2}");
}

// Q19
Console.WriteLine("\n=== Q19 ===");
var transcript = db.EnrollmentList
        .Where(enrollment => enrollment.Student.StudentNumber == "S202300178"
            && enrollment.FinalGrade != null)
        .OrderBy(enrollment => enrollment.Section.Term.StartDate)
        .ThenBy(enrollment => enrollment.Section.Course.Code)
        .Select(enrollment => new
        {
            enrollment.Section.Term.TermCode,
            CourseCode = enrollment.Section.Course.Code,
            enrollment.FinalGrade,
            enrollment.Section.Course.CreditHours,
            Passed = enrollment.FinalGrade != "F"
        })
        .ToList();

var creditsEarned = transcript
        .Where(course => course.Passed)
        .Sum(course => course.CreditHours);

var lastTerm = transcript
        .Select(course => course.TermCode)
        .LastOrDefault() ?? "none";

foreach (var item in transcript)
{
    Console.WriteLine($"{item.TermCode}  {item.CourseCode}  {item.FinalGrade,-2}  {item.CreditHours:0}h");
}
Console.WriteLine($"Credits earned: {creditsEarned:0}h  |  Last term: {lastTerm}");

// Q20
Console.WriteLine("\n=== Q20 ===");
var extraSection = db.CourseList
        .Select(course => new
        {
            course.Code,
            SpringSections = course.Sections
                .Where(section => section.Term.TermCode == "2026-SPRING")
                .ToList()
        })
        .Where(course => course.SpringSections.Any()
            && course.SpringSections.All(section => section.Capacity > 0
                && (double)section.Enrollments.Count(enrollment =>
                    enrollment.EnrollmentStatus.Code == "ENROLLED") / section.Capacity >= 0.80)
            && course.SpringSections.Any(section =>
                section.Enrollments.Any(enrollment =>
                    enrollment.EnrollmentStatus.Code == "WAITLIST")));

foreach (var item in extraSection)
{
    Console.WriteLine($"{item.Code}: {item.SpringSections.Count} sections");
}
