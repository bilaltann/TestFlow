def calculate_student_average(grades: list[float]) -> float:
    """
    Calculate the arithmetic mean of a list of student grades.
    
    Args:
        grades: A list of numerical grades (integers or floats).
    
    Returns:
        The average grade as a float. Returns 0.0 if the list is empty.
    
    Raises:
        TypeError: If grades is not a list or contains non-numeric values.
    
    Example:
        >>> calculate_student_average([85, 90, 78, 92])
        86.25
    """
    if not isinstance(grades, list):
        raise TypeError("Grades must be provided as a list.")
    
    if len(grades) == 0:
        return 0.0
    
    total_sum: float = sum(grades)
    average: float = total_sum / len(grades)
    
    return round(average, 2)