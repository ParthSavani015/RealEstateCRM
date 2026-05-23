using Real_Estate.Models;
using System.Data;
using System;
using System.Collections.Generic;

namespace Real_Estate.Classes
{
    public class ClsTodo
    {
        private readonly MySQLDB _db;

        public ClsTodo(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        #region Todo Priority Type Master

        public List<TodoPriorityTypeModel> GetAllPriorityTypes()
        {
            var query = "SELECT * FROM todo_priority_type_master WHERE IsActive = 1 ORDER BY TypeName";
            var dt = _db.GetData(query);
            var list = new List<TodoPriorityTypeModel>();

            foreach (DataRow row in dt.Rows)
            {
                list.Add(new TodoPriorityTypeModel
                {
                    Id = Convert.ToInt32(row["Id"]),
                    TypeName = row["TypeName"]?.ToString(),
                    IsActive = row["IsActive"] != DBNull.Value ? Convert.ToInt32(row["IsActive"]) : null,
                    DOC = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    DOM = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null
                });
            }
            return list;
        }

        #endregion

        #region Todo List Master

        public List<TodoListModel> GetAllTodos(int? userId = null)
        {
            var query = @"SELECT t.*, p.TypeName AS PriorityName 
                          FROM todo_list_master t
                          LEFT JOIN todo_priority_type_master p ON t.PriorityId = p.Id";
            
            var parameters = new Dictionary<string, object>();
            if (userId.HasValue)
            {
                query += " WHERE t.UserId = @UserId";
                parameters.Add("@UserId", userId.Value);
            }
            query += " ORDER BY t.DueDate ASC, t.Id DESC";

            var dt = _db.GetData(query, parameters);
            var list = new List<TodoListModel>();

            foreach (DataRow row in dt.Rows)
            {
                list.Add(new TodoListModel
                {
                    Id = Convert.ToInt32(row["Id"]),
                    UserId = row["UserId"] != DBNull.Value ? Convert.ToInt32(row["UserId"]) : null,
                    Title = row["Title"]?.ToString(),
                    Description = row["Description"]?.ToString(),
                    PriorityId = row["PriorityId"] != DBNull.Value ? Convert.ToInt32(row["PriorityId"]) : null,
                    DueDate = row["DueDate"] != DBNull.Value ? Convert.ToDateTime(row["DueDate"]) : null,
                    IsCompleted = row["IsCompleted"] != DBNull.Value ? Convert.ToBoolean(row["IsCompleted"]) : null,
                    DOC = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    DOM = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null,
                    PriorityName = row["PriorityName"]?.ToString()
                });
            }
            return list;
        }

        public TodoListModel? GetTodoById(int id)
        {
            var query = @"SELECT t.*, p.TypeName AS PriorityName 
                          FROM todo_list_master t
                          LEFT JOIN todo_priority_type_master p ON t.PriorityId = p.Id
                          WHERE t.Id = @Id";
            var parameters = new Dictionary<string, object> { { "@Id", id } };
            var dt = _db.GetData(query, parameters);

            if (dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];
            return new TodoListModel
            {
                Id = Convert.ToInt32(row["Id"]),
                UserId = row["UserId"] != DBNull.Value ? Convert.ToInt32(row["UserId"]) : null,
                Title = row["Title"]?.ToString(),
                Description = row["Description"]?.ToString(),
                PriorityId = row["PriorityId"] != DBNull.Value ? Convert.ToInt32(row["PriorityId"]) : null,
                DueDate = row["DueDate"] != DBNull.Value ? Convert.ToDateTime(row["DueDate"]) : null,
                IsCompleted = row["IsCompleted"] != DBNull.Value ? Convert.ToBoolean(row["IsCompleted"]) : null,
                DOC = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                DOM = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null,
                PriorityName = row["PriorityName"]?.ToString()
            };
        }

        public ResponseModel SaveTodo(TodoListModel model)
        {
            var response = new ResponseModel();
            try
            {
                var parameters = new Dictionary<string, object>
                {
                    { "@UserId", model.UserId.HasValue ? model.UserId.Value : (object)DBNull.Value },
                    { "@Title", string.IsNullOrEmpty(model.Title) ? (object)DBNull.Value : model.Title },
                    { "@Description", string.IsNullOrEmpty(model.Description) ? (object)DBNull.Value : model.Description },
                    { "@PriorityId", model.PriorityId.HasValue ? model.PriorityId.Value : (object)DBNull.Value },
                    { "@DueDate", model.DueDate.HasValue ? model.DueDate.Value : (object)DBNull.Value },
                    { "@IsCompleted", model.IsCompleted.HasValue ? (model.IsCompleted.Value ? 1 : 0) : (object)DBNull.Value }
                };

                if (model.Id > 0)
                {
                    parameters.Add("@Id", model.Id);
                    var query = @"UPDATE todo_list_master 
                                  SET UserId = @UserId, Title = @Title, Description = @Description, 
                                      PriorityId = @PriorityId, DueDate = @DueDate, IsCompleted = @IsCompleted, DOM = NOW() 
                                  WHERE Id = @Id";
                    _db.ExecuteQuery(query, parameters);
                    response.Message = "Todo updated successfully!";
                }
                else
                {
                    var query = @"INSERT INTO todo_list_master (UserId, Title, Description, PriorityId, DueDate, IsCompleted, DOC, DOM) 
                                  VALUES (@UserId, @Title, @Description, @PriorityId, @DueDate, @IsCompleted, NOW(), NOW())";
                    _db.ExecuteInsert(query, parameters);
                    response.Message = "Todo added successfully!";
                }
                response.Status = true;
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        public ResponseModel DeleteTodo(int id)
        {
            var response = new ResponseModel();
            try
            {
                // Physical delete from todo_list_master
                var query = "DELETE FROM todo_list_master WHERE Id = @Id";
                var parameters = new Dictionary<string, object> { { "@Id", id } };
                _db.ExecuteQuery(query, parameters);
                response.Status = true;
                response.Message = "Todo deleted successfully!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        public ResponseModel ToggleTodoCompletion(int id, bool isCompleted)
        {
            var response = new ResponseModel();
            try
            {
                var query = "UPDATE todo_list_master SET IsCompleted = @IsCompleted, DOM = NOW() WHERE Id = @Id";
                var parameters = new Dictionary<string, object> 
                { 
                    { "@Id", id },
                    { "@IsCompleted", isCompleted ? 1 : 0 }
                };
                _db.ExecuteQuery(query, parameters);
                response.Status = true;
                response.Message = isCompleted ? "Todo marked as completed!" : "Todo marked as pending!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        #endregion
    }
}
