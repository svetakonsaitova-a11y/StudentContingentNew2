namespace StudentContingent.Domain.Model;

// статус студента
public enum StudentStatus
{
    NotEnrolled,     // не зачислен
    Studying,        // обучается
    AcademicLeave,   // академ
    Expelled,        // отчислен
    Graduated        // выпускник
}

// тип события движения контингента
public enum MovementType
{
    Enrollment,       // зачисление
    CourseTransfer,   // перевод на следующий курс
    GroupTransfer,    // перевод в другую группу
    AcademicLeave,    // академический отпуск
    ReturnFromLeave,  // выход из академа
    Expulsion,        // отчисление
    Reinstatement,    // восстановление
    Graduation,       // выпуск
    FundingChange     // изменение финансирования или целевого характера обучения
}

// основа обучения
public enum FundingBasis
{
    Budget,     // бюджет
    Contract    // договор; целевое обучение учитывается отдельным признаком
}

// вид контакта
public enum ContactType
{
    Phone,
    Email,
    Address
}
