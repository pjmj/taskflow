import { useState } from 'react';
import { Avatar, Box, Button, Stack, TextField, Typography } from '@mui/material';
import { useAddComment, useComments } from '../../hooks/queries';
import { QueryState } from '../QueryState';
import { useUserName } from '../UserName';
import { useAuth } from '../../auth/AuthContext';
import { errorMessage } from '../../api/client';
import type { Comment } from '../../api/types';

function CommentRow({ comment }: { comment: Comment }) {
  const author = useUserName(comment.authorId);
  const initials = author
    .split(' ')
    .map((p) => p[0])
    .join('')
    .slice(0, 2)
    .toUpperCase();
  return (
    <Box sx={{ display: 'flex', gap: 1.5 }}>
      <Avatar sx={{ width: 32, height: 32, fontSize: 14 }}>{initials}</Avatar>
      <Box>
        <Typography variant="body2">
          <strong>{author}</strong>{' '}
          <Typography component="span" variant="caption" color="text.secondary">
            {new Date(comment.createdAt).toLocaleString()}
          </Typography>
        </Typography>
        <Typography variant="body2" sx={{ whiteSpace: 'pre-wrap' }}>
          {comment.body}
        </Typography>
      </Box>
    </Box>
  );
}

export function CommentList({ taskId, canComment }: { taskId: string; canComment: boolean }) {
  const { user } = useAuth();
  const commentsQuery = useComments(taskId);
  const addComment = useAddComment(taskId);
  const [body, setBody] = useState('');
  const [error, setError] = useState<string | null>(null);

  async function submit() {
    if (!user || !body.trim()) return;
    setError(null);
    try {
      await addComment.mutateAsync({ authorId: user.id, body: body.trim() });
      setBody('');
    } catch (err) {
      setError(errorMessage(err, 'Could not add comment.'));
    }
  }

  return (
    <Box>
      <Typography variant="subtitle2" gutterBottom>
        Comments
      </Typography>
      <QueryState query={commentsQuery} isEmpty={(data) => data.length === 0} emptyMessage="No comments yet.">
        {(comments) => (
          <Stack spacing={2} sx={{ mb: 2 }}>
            {comments.map((comment) => (
              <CommentRow key={comment.id} comment={comment} />
            ))}
          </Stack>
        )}
      </QueryState>

      {canComment && (
        <Stack spacing={1} sx={{ mt: 2 }}>
          {error && (
            <Typography variant="caption" color="error">
              {error}
            </Typography>
          )}
          <TextField
            placeholder="Add a comment…"
            value={body}
            onChange={(e) => setBody(e.target.value)}
            multiline
            minRows={2}
            fullWidth
            size="small"
          />
          <Box sx={{ display: 'flex', justifyContent: 'flex-end' }}>
            <Button variant="contained" size="small" onClick={submit} disabled={!body.trim() || addComment.isPending}>
              Comment
            </Button>
          </Box>
        </Stack>
      )}
    </Box>
  );
}
