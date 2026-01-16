using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using System.Linq.Expressions;

namespace RehabCenter.Application.Specifications;

/// <summary>
/// Specification Pattern для сложных запросов к пациентам
/// Улучшает читаемость и переиспользование логики запросов
/// </summary>
public abstract class Specification<T>
{
    public abstract Expression<Func<T, bool>> ToExpression();

    public Specification<T> And(Specification<T> specification)
    {
        return new AndSpecification<T>(this, specification);
    }

    public Specification<T> Or(Specification<T> specification)
    {
        return new OrSpecification<T>(this, specification);
    }
}

public class AndSpecification<T> : Specification<T>
{
    private readonly Specification<T> _left;
    private readonly Specification<T> _right;

    public AndSpecification(Specification<T> left, Specification<T> right)
    {
        _left = left;
        _right = right;
    }

    public override Expression<Func<T, bool>> ToExpression()
    {
        var leftExpression = _left.ToExpression();
        var rightExpression = _right.ToExpression();

        var parameter = Expression.Parameter(typeof(T));
        var body = Expression.AndAlso(
            Expression.Invoke(leftExpression, parameter),
            Expression.Invoke(rightExpression, parameter));

        return Expression.Lambda<Func<T, bool>>(body, parameter);
    }
}

public class OrSpecification<T> : Specification<T>
{
    private readonly Specification<T> _left;
    private readonly Specification<T> _right;

    public OrSpecification(Specification<T> left, Specification<T> right)
    {
        _left = left;
        _right = right;
    }

    public override Expression<Func<T, bool>> ToExpression()
    {
        var leftExpression = _left.ToExpression();
        var rightExpression = _right.ToExpression();

        var parameter = Expression.Parameter(typeof(T));
        var body = Expression.OrElse(
            Expression.Invoke(leftExpression, parameter),
            Expression.Invoke(rightExpression, parameter));

        return Expression.Lambda<Func<T, bool>>(body, parameter);
    }
}

/// <summary>
/// Спецификация для активных пациентов
/// </summary>
public class ActivePatientSpecification : Specification<Patient>
{
    public override Expression<Func<Patient, bool>> ToExpression()
    {
        return p => !p.IsDeleted;
    }
}

/// <summary>
/// Спецификация для пациентов по возрасту
/// </summary>
public class PatientByAgeSpecification : Specification<Patient>
{
    private readonly int? _minAge;
    private readonly int? _maxAge;

    public PatientByAgeSpecification(int? minAge = null, int? maxAge = null)
    {
        _minAge = minAge;
        _maxAge = maxAge;
    }

    public override Expression<Func<Patient, bool>> ToExpression()
    {
        return p =>
            (!_minAge.HasValue || (DateTime.UtcNow.Year - p.DateOfBirth.Year - 
                (DateTime.UtcNow.Date < p.DateOfBirth.Date.AddYears(DateTime.UtcNow.Year - p.DateOfBirth.Year) ? 1 : 0)) >= _minAge.Value) &&
            (!_maxAge.HasValue || (DateTime.UtcNow.Year - p.DateOfBirth.Year - 
                (DateTime.UtcNow.Date < p.DateOfBirth.Date.AddYears(DateTime.UtcNow.Year - p.DateOfBirth.Year) ? 1 : 0)) <= _maxAge.Value);
    }
}

/// <summary>
/// Спецификация для пациентов с активными курсами
/// </summary>
public class PatientWithActiveCoursesSpecification : Specification<Patient>
{
    public override Expression<Func<Patient, bool>> ToExpression()
    {
        return p => p.RehabilitationCourses.Any(c => !c.IsDeleted && c.Status == Core.Enums.CourseStatus.Active);
    }
}

/// <summary>
/// Спецификация для пациентов с диагнозами
/// </summary>
public class PatientWithDiagnosesSpecification : Specification<Patient>
{
    public override Expression<Func<Patient, bool>> ToExpression()
    {
        return p => p.Diagnoses.Any(d => !d.IsDeleted);
    }
}

