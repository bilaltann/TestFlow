from typing import List, Dict, Union, Optional


def calculate_student_average(grades: List[Union[int, float]]) -> float:
    """
    Calculate the arithmetic mean of a list of student grades.
    
    This function takes a list of numerical values representing student grades
    and returns their arithmetic average. If the input list is empty, it returns 0.0.
    
    Args:
        grades (List[Union[int, float]]): A list of numerical grades.
                                          Each grade should be between 0 and 100.
    
    Returns:
        float: The average grade rounded to 2 decimal places.
               Returns 0.0 if the list is empty.
    
    Raises:
        TypeError: If grades is not a list or contains non-numeric values.
        ValueError: If any grade is negative or greater than 100.
    
    Example:
        >>> calculate_student_average([85, 90, 78, 92])
        86.25
        >>> calculate_student_average([])
        0.0
    """
    if not isinstance(grades, list):
        raise TypeError("Grades must be provided as a list.")
    
    if len(grades) == 0:
        return 0.0
    
    for grade in grades:
        if not isinstance(grade, (int, float)):
            raise TypeError("All grades must be numeric values.")
        if grade < 0 or grade > 100:
            raise ValueError("Grades must be between 0 and 100.")
    
    total_sum: float = sum(grades)
    average: float = total_sum / len(grades)
    
    return round(average, 2)


def get_passing_students(students: List[Dict[str, Union[str, List[float]]]]) -> List[str]:
    """
    Identify students who have passed based on their average grade.
    
    Args:
        students (List[Dict]): A list of student dictionaries.
                              Each dictionary must contain 'name' (str) and 
                              'grades' (List[float]) keys.
    
    Returns:
        List[str]: A list of names of students who have an average grade >= 60.
    
    Example:
        >>> students = [
        ...     {"name": "Alice", "grades": [85, 90, 88]},
        ...     {"name": "Bob", "grades": [50, 55, 60]}
        ... ]
        >>> get_passing_students(students)
        ['Alice']
    """
    passing_students: List[str] = []
    
    for student in students:
        if not isinstance(student, dict):
            continue
        
        name: Optional[str] = student.get("name")
        grades: Optional[List[float]] = student.get("grades")
        
        if name is None or grades is None:
            continue
        
        average: float = calculate_student_average(grades)
        
        if average >= 60:
            passing_students.append(name)
    
    return passing_students


def generate_student_report(
    students: List[Dict[str, Union[str, List[float]]]]
) -> List[Dict[str, Union[str, float]]]:
    """
    Generate a comprehensive report for all students.
    
    Args:
        students (List[Dict]): A list of student dictionaries.
    
    Returns:
        List[Dict]: A list of report dictionaries, each containing:
            - name (str): Student name
            - average (float): Average grade
            - status (str): "Passed" or "Failed"
    
    Example:
        >>> students = [{"name": "Alice", "grades": [85, 90, 88]}]
        >>> generate_student_report(students)
        [{'name': 'Alice', 'average': 87.67, 'status': 'Passed'}]
    """
    report: List[Dict[str, Union[str, float]]] = []
    
    for student in students:
        name: Optional[str] = student.get("name")
        grades: Optional[List[float]] = student.get("grades")
        
        if name is None or grades is None:
            continue
        
        average: float = calculate_student_average(grades)
        status: str = "Passed" if average >= 60 else "Failed"
        
        report.append({
            "name": name,
            "average": average,
            "status": status
        })
    
    return report


if __name__ == "__main__":
    sample_students: List[Dict[str, Union[str, List[float]]]] = [
        {"name": "Alice", "grades": [85.0, 90.0, 88.0]},
        {"name": "Bob", "grades": [50.0, 55.0, 60.0]},
        {"name": "Charlie", "grades": [70.0, 75.0, 80.0]}
    ]
    
    print("Passing Students:", get_passing_students(sample_students))
    print("\nDetailed Report:")
    for entry in generate_student_report(sample_students):
        print(f"{entry['name']}: {entry['average']} - {entry['status']}")
