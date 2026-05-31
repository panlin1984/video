<template>
  <div class="users-page">
    <div class="page-header">
      <div>
        <h2 class="page-title">用户管理</h2>
        <p class="page-desc">管理系统用户账号和角色</p>
      </div>
      <div class="header-actions">
        <el-input
          v-model="searchQuery"
          placeholder="搜索用户名或邮箱..."
          clearable
          class="search-input"
          @keyup.enter="loadUsers"
          @clear="loadUsers"
        >
          <template #prefix><el-icon><Search /></el-icon></template>
        </el-input>
        <el-button type="primary" @click="openCreateDialog">
          <el-icon><Plus /></el-icon> 新建用户
        </el-button>
      </div>
    </div>

    <!-- User Table -->
    <el-card shadow="never" class="table-card">
      <el-table :data="users" v-loading="loading" stripe>
        <el-table-column prop="Id" label="ID" width="60" />
        <el-table-column prop="Username" label="用户名" min-width="120">
          <template #default="{ row }">
            <span class="user-name">{{ row.Username }}</span>
          </template>
        </el-table-column>
        <el-table-column prop="Email" label="邮箱" min-width="180" />
        <el-table-column prop="Role" label="角色" width="100" align="center">
          <template #default="{ row }">
            <el-tag
              :type="row.Role === 'Admin' ? 'warning' : 'info'"
              size="small"
              effect="plain"
            >{{ row.Role === 'Admin' ? '管理员' : '普通用户' }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="CreatedAt" label="创建时间" width="170">
          <template #default="{ row }">
            {{ formatDate(row.CreatedAt) }}
          </template>
        </el-table-column>
        <el-table-column label="操作" width="180" align="center" fixed="right">
          <template #default="{ row }">
            <el-button size="small" type="primary" @click="openEditDialog(row)">编辑</el-button>
            <el-button
              size="small"
              type="danger"
              :disabled="row.Id === 1" 
              @click="handleDelete(row)"
            >删除</el-button>
          </template>
        </el-table-column>
      </el-table>
      <div v-if="users.length === 0 && !loading" class="empty-state">
        <el-empty description="暂无用户" :image-size="80" />
      </div>
    </el-card>

    <!-- Create/Edit Dialog -->
    <el-dialog
      v-model="dialogVisible"
      :title="editingUser ? '编辑用户' : '新建用户'"
      width="460px"
      destroy-on-close
    >
      <el-form
        ref="formRef"
        :model="form"
        :rules="formRules"
        label-position="top"
        @keyup.enter="handleSubmit"
      >
        <el-form-item label="用户名" prop="Username" v-if="!editingUser">
          <el-input v-model="form.Username" placeholder="3-50个字符" />
        </el-form-item>
        <el-form-item v-else label="用户名">
          <el-input :value="editingUser.Username" disabled />
        </el-form-item>

        <el-form-item label="邮箱" prop="Email" v-if="!editingUser">
          <el-input v-model="form.Email" placeholder="email@example.com" />
        </el-form-item>
        <el-form-item v-else label="邮箱">
          <el-input :value="editingUser.Email" disabled />
        </el-form-item>

        <el-form-item label="密码" :prop="editingUser ? null : 'Password'">
          <el-input
            v-model="form.Password"
            type="password"
            show-password
            :placeholder="editingUser ? '留空不修改密码' : '至少6个字符'"
          />
        </el-form-item>

        <el-form-item label="角色">
          <el-select v-model="form.Role" style="width: 100%">
            <el-option value="User" label="普通用户 (User)" />
            <el-option value="Admin" label="管理员 (Admin)" />
          </el-select>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="submitting" @click="handleSubmit">
          {{ editingUser ? '保存' : '创建' }}
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Search, Plus } from '@element-plus/icons-vue'
import { getUsers, createUser, updateUser, deleteUser } from '@/api/admin'
import type { UserListItem } from '@/types/api'
import type { FormInstance, FormRules } from 'element-plus'

const loading = ref(false)
const searchQuery = ref('')
const users = ref<UserListItem[]>([])

const dialogVisible = ref(false)
const editingUser = ref<UserListItem | null>(null)
const submitting = ref(false)
const formRef = ref<FormInstance>()

const form = reactive({
  Username: '',
  Email: '',
  Password: '',
  Role: 'User'
})

const formRules: FormRules = {
  Username: [
    { required: true, message: '请输入用户名', trigger: 'blur' },
    { min: 3, max: 50, message: '3-50个字符', trigger: 'blur' }
  ],
  Email: [
    { required: true, message: '请输入邮箱', trigger: 'blur' },
    { type: 'email', message: '格式不正确', trigger: 'blur' }
  ],
  Password: [
    { required: true, message: '请输入密码', trigger: 'blur' },
    { min: 6, message: '至少6个字符', trigger: 'blur' }
  ]
}

async function loadUsers() {
  loading.value = true
  try {
    const res = await getUsers(searchQuery.value || undefined)
    users.value = res.data
  } catch (err: any) {
    ElMessage.error(err.response?.data?.message || '加载用户列表失败')
  } finally {
    loading.value = false
  }
}

function openCreateDialog() {
  editingUser.value = null
  form.Username = ''
  form.Email = ''
  form.Password = ''
  form.Role = 'User'
  dialogVisible.value = true
}

function openEditDialog(user: UserListItem) {
  editingUser.value = user
  form.Username = user.Username
  form.Email = user.Email
  form.Password = ''
  form.Role = user.Role
  dialogVisible.value = true
}

async function handleSubmit() {
  if (!formRef.value) return
  await formRef.value.validate(async (valid) => {
    if (!valid) return
    submitting.value = true
    try {
      if (editingUser.value) {
        const payload: any = { Role: form.Role }
        if (form.Password) payload.NewPassword = form.Password
        await updateUser(editingUser.value.Id, payload)
        ElMessage.success('用户已更新')
      } else {
        await createUser({
          Username: form.Username,
          Email: form.Email,
          Password: form.Password,
          Role: form.Role
        })
        ElMessage.success('用户已创建')
      }
      dialogVisible.value = false
      await loadUsers()
    } catch (err: any) {
      ElMessage.error(err.response?.data?.Message || err.response?.data?.message || '操作失败')
    } finally {
      submitting.value = false
    }
  })
}

async function handleDelete(user: UserListItem) {
  try {
    await ElMessageBox.confirm(
      `确定要删除用户「${user.Username}」吗？此操作不可撤销！`,
      '删除确认',
      { confirmButtonText: '确定删除', cancelButtonText: '取消', type: 'warning' }
    )
    await deleteUser(user.Id)
    ElMessage.success('用户已删除')
    await loadUsers()
  } catch (e: any) {
    if (e !== 'cancel') {
      ElMessage.error(e.response?.data?.Message || e.response?.data?.message || '删除失败')
    }
  }
}

function formatDate(s: string): string {
  return new Date(s).toLocaleString('zh-CN', {
    year: 'numeric', month: '2-digit', day: '2-digit',
    hour: '2-digit', minute: '2-digit'
  })
}

onMounted(() => loadUsers())
</script>

<style scoped>
.users-page {
  animation: fadeIn 0.3s ease;
}

.page-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  margin-bottom: var(--space-xl);
  gap: var(--space-md);
  flex-wrap: wrap;
}

.page-title {
  font-family: var(--font-display);
  font-size: 22px;
  font-weight: 700;
  color: var(--color-text-primary);
  margin: 0 0 var(--space-xs);
  letter-spacing: -0.3px;
}

.page-desc {
  color: var(--color-text-tertiary);
  font-size: 14px;
  margin: 0;
}

.header-actions {
  display: flex;
  gap: var(--space-md);
  align-items: center;
}

.search-input {
  width: 220px;
}

.table-card {
  border-radius: var(--radius-md);
}

.table-card :deep(.el-card__body) {
  padding: var(--space-md);
}

.user-name {
  font-weight: 500;
  color: var(--color-text-primary);
}

.empty-state {
  padding: var(--space-2xl) 0;
}
</style>
