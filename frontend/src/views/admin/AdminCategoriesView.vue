<template>
  <div class="admin-categories">
    <!-- 操作栏 -->
    <div class="action-bar">
      <div class="action-left">
        <el-button type="primary" @click="openCreateDialog">
          <el-icon><Plus /></el-icon>
          新增分类
        </el-button>
      </div>
      <div class="action-right">
        <el-button :icon="Refresh" :loading="loading" @click="loadCategories">刷新</el-button>
      </div>
    </div>

    <!-- 分类列表表格 -->
    <el-card class="table-card" shadow="never">
      <el-table
        :data="categories"
        v-loading="loading"
        stripe
        border
        style="width: 100%"
        empty-text="暂无分类数据"
      >
        <el-table-column prop="Id" label="ID" width="60" align="center" />

        <el-table-column prop="Name" label="名称" min-width="160">
          <template #default="{ row }">
            <div class="category-name-cell">
              <el-icon class="category-icon"><FolderOpened /></el-icon>
              <span class="category-name">{{ row.Name }}</span>
            </div>
          </template>
        </el-table-column>

        <el-table-column prop="Slug" label="标识" width="160">
          <template #default="{ row }">
            <el-text type="info" style="font-family: monospace; font-size: 12px">{{ row.Slug }}</el-text>
          </template>
        </el-table-column>

        <el-table-column prop="Description" label="描述" min-width="200" show-overflow-tooltip>
          <template #default="{ row }">
            <span v-if="row.Description" class="desc-text">{{ row.Description }}</span>
            <span v-else class="text-muted">暂无描述</span>
          </template>
        </el-table-column>

        <el-table-column prop="SortOrder" label="排序" width="80" align="center">
          <template #default="{ row }">
            <el-tag size="small" effect="plain">{{ row.SortOrder }}</el-tag>
          </template>
        </el-table-column>

        <el-table-column prop="VideoCount" label="视频数量" width="100" align="center">
          <template #default="{ row }">
            <el-tag v-if="row.VideoCount > 0" size="small" type="success">{{ row.VideoCount }}</el-tag>
            <span v-else class="text-muted">0</span>
          </template>
        </el-table-column>

        <el-table-column label="操作" width="200" fixed="right" align="center">
          <template #default="{ row }">
            <el-button size="small" type="primary" @click="openEditDialog(row)">编辑</el-button>
            <el-button
              size="small"
              type="danger"
              :disabled="row.VideoCount > 0"
              @click="handleDelete(row)"
            >
              删除
            </el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <!-- 新增 / 编辑分类弹窗 -->
    <el-dialog
      v-model="dialogVisible"
      :title="isEditing ? '编辑分类' : '新增分类'"
      width="520px"
      destroy-on-close
      :close-on-click-modal="false"
    >
      <el-form
        ref="formRef"
        :model="form"
        :rules="formRules"
        label-width="80px"
        label-position="right"
        @submit.prevent="submitForm"
      >
        <el-form-item label="名称" prop="Name">
          <el-input
            v-model="form.Name"
            placeholder="请输入分类名称，如「科技」"
            maxlength="50"
            show-word-limit
          />
        </el-form-item>

        <el-form-item label="标识" prop="Slug">
          <el-input
            v-model="form.Slug"
            placeholder="URL 友好标识，如「technology」"
            maxlength="50"
            show-word-limit
          >
            <template #prefix>
              <el-icon><Link /></el-icon>
            </template>
          </el-input>
          <div class="form-tip">Slug 用于 URL 路径，创建后建议不频繁修改</div>
        </el-form-item>

        <el-form-item label="描述">
          <el-input
            v-model="form.Description"
            type="textarea"
            :rows="3"
            placeholder="可选的分类描述"
            maxlength="200"
            show-word-limit
          />
        </el-form-item>

        <el-form-item label="排序">
          <el-input-number
            v-model="form.SortOrder"
            :min="0"
            :max="99999"
            :step="1"
            controls-position="right"
            style="width: 160px"
          />
          <div class="form-tip">数字越小越靠前，默认 0</div>
        </el-form-item>
      </el-form>

      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="submitting" @click="submitForm">
          {{ isEditing ? '保存修改' : '创建分类' }}
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { getCategories, createCategory, updateCategory, deleteCategory } from '@/api/categories'
import type { CategoryDto, CreateCategoryRequest, UpdateCategoryRequest } from '@/types/api'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Plus, Refresh, FolderOpened, Link } from '@element-plus/icons-vue'
import type { FormInstance, FormRules } from 'element-plus'

const loading = ref(false)
const categories = ref<CategoryDto[]>([])

// 弹窗状态
const dialogVisible = ref(false)
const isEditing = ref(false)
const editingId = ref<number | null>(null)
const submitting = ref(false)
const formRef = ref<FormInstance>()

const form = reactive({
  Name: '',
  Slug: '',
  Description: '',
  SortOrder: 0
})

// 表单校验规则
const formRules: FormRules = {
  Name: [
    { required: true, message: '请输入分类名称', trigger: 'blur' },
    { min: 1, max: 50, message: '长度在 1 到 50 个字符', trigger: 'blur' }
  ],
  Slug: [
    { required: true, message: '请输入分类标识', trigger: 'blur' },
    { min: 1, max: 50, message: '长度在 1 到 50 个字符', trigger: 'blur' },
    {
      pattern: /^[a-z0-9]+(-[a-z0-9]+)*$/,
      message: '仅支持小写字母、数字和中划线（如：my-category）',
      trigger: 'blur'
    }
  ]
}

/** 加载分类列表 */
async function loadCategories() {
  loading.value = true
  try {
    const res = await getCategories()
    categories.value = res.data
  } catch (e: any) {
    ElMessage.error('加载分类列表失败: ' + (e.response?.data?.message || e.message || '未知错误'))
  } finally {
    loading.value = false
  }
}

/** 打开新增弹窗 */
function openCreateDialog() {
  isEditing.value = false
  editingId.value = null
  form.Name = ''
  form.Slug = ''
  form.Description = ''
  form.SortOrder = 0
  dialogVisible.value = true
  // 下次打开时清除校验状态
  formRef.value?.clearValidate()
}

/** 打开编辑弹窗 */
function openEditDialog(row: CategoryDto) {
  isEditing.value = true
  editingId.value = row.Id
  form.Name = row.Name
  form.Slug = row.Slug
  form.Description = row.Description || ''
  form.SortOrder = row.SortOrder
  dialogVisible.value = true
  formRef.value?.clearValidate()
}

/** 提交表单（新增/编辑） */
async function submitForm() {
  const valid = await formRef.value?.validate().catch(() => false)
  if (!valid) return

  submitting.value = true
  try {
    if (isEditing.value && editingId.value !== null) {
      const data: UpdateCategoryRequest = {
        Name: form.Name,
        Slug: form.Slug,
        Description: form.Description || undefined,
        SortOrder: form.SortOrder
      }
      await updateCategory(editingId.value, data)
      ElMessage.success('分类更新成功')
    } else {
      const data: CreateCategoryRequest = {
        Name: form.Name,
        Slug: form.Slug,
        Description: form.Description || undefined,
        SortOrder: form.SortOrder
      }
      await createCategory(data)
      ElMessage.success('分类创建成功')
    }
    dialogVisible.value = false
    loadCategories()
  } catch (e: any) {
    const msg = e.response?.data?.message || e.message || '操作失败'
    ElMessage.error(msg)
  } finally {
    submitting.value = false
  }
}

/** 删除分类 */
async function handleDelete(row: CategoryDto) {
  if (row.VideoCount > 0) {
    ElMessage.warning(`「${row.Name}」分类下有 ${row.VideoCount} 个视频，无法删除`)
    return
  }

  try {
    await ElMessageBox.confirm(
      `确定删除分类「${row.Name}」？`,
      '删除确认',
      {
        confirmButtonText: '确定删除',
        cancelButtonText: '取消',
        type: 'warning'
      }
    )

    await deleteCategory(row.Id)
    ElMessage.success('删除成功')
    loadCategories()
  } catch (e: any) {
    if (e !== 'cancel') {
      ElMessage.error('删除失败: ' + (e.response?.data?.message || e.message))
    }
  }
}

onMounted(() => {
  loadCategories()
})
</script>

<style scoped>
.admin-categories {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
  animation: fadeIn 0.3s ease;
}

/* 操作栏 */
.action-bar {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.action-left {
  display: flex;
  align-items: center;
  gap: var(--space-sm);
}

.action-right {
  display: flex;
  align-items: center;
  gap: var(--space-sm);
}

/* 表格卡片 */
.table-card {
  border-radius: var(--radius-md);
}

.table-card :deep(.el-card__body) {
  padding: var(--space-md);
}

/* 分类名称单元格 */
.category-name-cell {
  display: flex;
  align-items: center;
  gap: 8px;
}

.category-icon {
  color: var(--color-accent);
  font-size: 18px;
}

.category-name {
  font-weight: 600;
  color: var(--color-text-primary);
}

.desc-text {
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 1.5;
}

.text-muted {
  color: var(--color-text-tertiary);
  font-size: 13px;
}

/* 表单提示 */
.form-tip {
  font-size: 12px;
  color: var(--color-text-tertiary);
  margin-top: 4px;
  line-height: 1.4;
}
</style>
